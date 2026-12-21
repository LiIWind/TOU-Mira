using CorsacCosmetics.Cosmetics;
using CorsacCosmetics.Cosmetics.AssetReaders;
using CorsacCosmetics.Cosmetics.Pets;
using CorsacCosmetics.Cosmetics.Sources;
using HarmonyLib;
using Reactor.Utilities.Extensions;
using TownOfUs.AnimationSystem;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfUs.Cosmetics;

/// <summary>
/// Pets drawn from PNG frames inside the mod. Each one is a copy of a pet from the mod's bundle, so the game moves it as
/// usual; only the picture is swapped, frame by frame, for the animation the game is playing.
/// </summary>
[HarmonyPatch]
public static class LilWindPets
{
    private const string Path = "TownOfUs.Resources.LilWind.Pets";

    // Pixels from the bottom of a frame to the feet, and the body height in pixels (see the frames).
    private const float FeetPixels = 20f;
    private const float BodyPixels = 150f;

    // BodyHeight: the height of the body in the world. Drop: how far down the picture goes, so the feet stand on the
    // shadow the game draws under the bundle pet.
    // HandFrames: how many hand_N.png frames replace the player's petting hand for this pet.
    private sealed record PetDefinition(string Id, string Name, string Template, float BodyHeight, float Drop,
        int HandFrames = 0)
    {
        public Dictionary<string, Sprite[]> Frames { get; } = [];
        public Sprite[]? HandSprites { get; set; }
        public Sprite[]? OverlaySprites { get; set; }
    }

    private sealed record Anim(string Name, int Count, float Fps, bool Loop);

    private static readonly Anim[] Anims =
    [
        new("idle", 4, 4f, true),
        new("walk", 8, 12f, true),
        new("sad", 4, 4f, false),
        new("scared", 2, 6f, true),
        new("petted", 4, 8f, true),
    ];

    private static readonly PetDefinition Ronaldo = new("Ronaldo", MiraLocaleManager.Get("LilWindPetRonaldo"),
        "BlackMinipostorPet.prefab", 0.43f, 0.323f);

    private static readonly PetDefinition[] Pets =
    [
        new("CuffedCrewmate", "Zakuty Crewmate", "BlackMinipostorPet.prefab", 0.37f, 0.323f),
        // Taller than the crewmate pet because the height includes the hat. Petting it throws a coin at it instead of
        // the usual stroke.
        new("Rabbi", "Rabin", "BlackMinipostorPet.prefab", 0.46f, 0.323f, HandFrames: 6),
        Ronaldo,
        new("Klakier", MiraLocaleManager.Get("LilWindPetKlakier"), "BlackMinipostorPet.prefab", 0.39f, 0.323f),
    ];

    private static readonly Dictionary<string, PetDefinition> ByTemplateName = [];
    private static readonly Dictionary<IntPtr, (AnimationClip? Clip, float Start)> States = [];
    private static GameObject? _holder;

    public static void Register()
    {
        try
        {
            var descriptors = Pets.Select(pet => new CosmeticDescriptor("LilWindPetsSource", "Lil Wind", pet.Name,
                CorsacCosmetics.Cosmetics.CosmeticType.Pet,
                new PetMetadata { Name = pet.Name, ReferenceName = TemplateName(pet), MatchPlayerColor = false },
                new Reader())).ToList();
            SourceRegistry.Instance.RegisterSource(new ManualCosmeticSource(descriptors));
        }
        catch (Exception e)
        {
            Error($"Could not add the Lil Wind pets: {e}");
        }
    }

    private static string TemplateName(PetDefinition pet) => $"LilWindPet_{pet.Id}";

    private sealed class Reader : ICosmeticAssetReader
    {
        public Task<Sprite> LoadSpriteAsync(string spriteKey) =>
            Task.FromException<Sprite>(new NotSupportedException(spriteKey));

        public Task<GameObject> LoadGameObjectAsync(string objectKey)
        {
            try
            {
                var pet = Pets.First(x => TemplateName(x) == objectKey);
                return Task.FromResult(GetTemplate(pet));
            }
            catch (Exception e)
            {
                return Task.FromException<GameObject>(e);
            }
        }
    }

    // A copy of the bundle's pet kept under an inactive object, so it is never seen; the game makes its pets from it.
    private static GameObject GetTemplate(PetDefinition pet)
    {
        if (!_holder)
        {
            _holder = new GameObject("LilWindPets").DontDestroy();
            _holder.SetActive(false);
        }

        var name = TemplateName(pet);
        var existing = _holder!.transform.Find(name);
        if (existing)
        {
            return existing.gameObject;
        }

        var prefab = TouAssets.MainBundle.LoadAsset<GameObject>(pet.Template)
                     ?? throw new InvalidOperationException($"{pet.Template} is missing");
        var template = Object.Instantiate(prefab, _holder.transform);
        template.name = name;

        var behaviour = template.GetComponent<PetBehaviour>();
        var main = behaviour.animator ? behaviour.animator.GetComponent<SpriteRenderer>() : null;
        var scale = main ? Mathf.Abs(main!.transform.lossyScale.y) : 1f;
        if (scale <= 0f)
        {
            scale = 1f;
        }

        LoadFrames(pet, BodyPixels * scale / pet.BodyHeight, scale);
        if (main)
        {
            main!.sprite = pet.Frames["idle"][0];
        }

        ByTemplateName[name] = pet;
        return template;
    }

    private static void LoadFrames(PetDefinition pet, float pixelsPerUnit, float scale)
    {
        if (pet.Frames.Count > 0)
        {
            return;
        }

        if (pet == Ronaldo)
        {
            // Two banks of 18 poses. Only the shirt number is pre-flipped in the second bank.
            var sheet = SpriteTools.LoadTextureFromResourcePath($"{Path}.{pet.Id}.Player.png", TownOfUsPlugin.TouAssembly);
            sheet.hideFlags = HideFlags.HideAndDontSave;
            var pivot = new Vector2(.5f, (FeetPixels + pet.Drop / scale * pixelsPerUnit) / 196f);
            var start = 0;
            foreach (var anim in Anims)
            {
                if (anim.Name == "petted")
                {
                    // The kick and pool have their own clock. Show idle if the short pet clip outlasts the hand.
                    pet.Frames[anim.Name] = pet.Frames["idle"];
                    continue;
                }

                var sprites = new Sprite[anim.Count * 2];
                for (var i = 0; i < sprites.Length; i++)
                {
                    var frame = start + i % anim.Count + (i >= anim.Count ? 18 : 0);
                    var rect = new Rect(frame % 6 * 216, (5 - frame / 6) * 196, 216, 196);
                    var sprite = Sprite.Create(sheet, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    sprite.hideFlags = HideFlags.HideAndDontSave;
                    sprites[i] = sprite;
                }

                pet.Frames[anim.Name] = sprites;
                start += anim.Count;
            }

            return;
        }

        foreach (var anim in Anims)
        {
            var frames = new Sprite[anim.Count];
            for (var i = 0; i < anim.Count; i++)
            {
                var texture = SpriteTools.LoadTextureFromResourcePath($"{Path}.{pet.Id}.{anim.Name}_{i}.png",
                    TownOfUsPlugin.TouAssembly);
                texture.hideFlags = HideFlags.HideAndDontSave;
                var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, (FeetPixels + pet.Drop / scale * pixelsPerUnit) / texture.height), pixelsPerUnit);
                sprite.hideFlags = HideFlags.HideAndDontSave;
                frames[i] = sprite;
            }

            pet.Frames[anim.Name] = frames;
        }
    }

    private static PetDefinition? Find(PetBehaviour pet)
    {
        if (ByTemplateName.Count == 0)
        {
            return null;
        }

        var name = pet.name;
        foreach (var (template, definition) in ByTemplateName)
        {
            if (name.StartsWith(template, StringComparison.Ordinal))
            {
                return definition;
            }
        }

        return null;
    }

    // After the game's animation has set its own picture for this frame.
    [HarmonyPatch(typeof(PetBehaviour), nameof(PetBehaviour.LateUpdate))]
    [HarmonyPostfix]
    public static void LateUpdatePostfix(PetBehaviour __instance)
    {
        var pet = Find(__instance);
        if (pet == null || !__instance.animator)
        {
            return;
        }

        if (pet.HandFrames > 0 || (pet == Ronaldo && (__instance.beingPet || Hands.Count > 0)))
        {
            TrackPettingHands(__instance, pet);
        }

        var main = __instance.animator.GetComponent<SpriteRenderer>();
        if (!main)
        {
            return;
        }

        var clip = __instance.animator.Clip;
        var anim = clip == __instance.walkClip ? "walk"
            : clip == __instance.sadClip ? "sad"
            : clip == __instance.scaredClip ? "scared"
            : clip == __instance.petClip ? "petted"
            : "idle";

        var key = __instance.Pointer;
        if (!States.TryGetValue(key, out var state) || state.Clip != clip)
        {
            if (States.Count > 256)
            {
                States.Clear();
            }

            state = (clip, Time.time);
            States[key] = state;
        }

        var info = Anims.First(x => x.Name == anim);
        var frames = pet.Frames[anim];
        var index = Mathf.FloorToInt((Time.time - state.Start) * info.Fps);
        index = info.Loop ? index % info.Count : Mathf.Min(index, info.Count - 1);
        if (pet == Ronaldo && (main.flipX ^ (main.transform.lossyScale.x < 0f)))
        {
            index += info.Count;
        }

        main.sprite = frames[index];

        // The bundle pet may have more parts; only our picture is shown.
        foreach (var renderer in __instance.renderers)
        {
            if (renderer && renderer != main)
            {
                renderer.sprite = null;
            }
        }
    }

    // The petting hand. The game plays its own hand animation; for a pet with HandFrames the picture is swapped for
    // the pet's hand_N.png frames, like the pet's own pictures above. Every player sees it, since they all know the pet.
    // The hand frames are drawn in the game's colour mask (red: the player's colour, blue: its shade), so the game
    // paints them in the player's colour. Things that keep their own colours (like the coin) are in overlay_N.png
    // frames, drawn on top with a plain material.

    // Height of the hand itself in a hand frame (the rest of the frame is room for the coin), and its middle, in
    // pixels from the bottom-left corner.
    private const float HandPixels = 175f;
    private static readonly Vector2 HandCenterPixels = new(102f, 282f);
    private const float HandFps = 8f;

    // The game's hand picture has room around the hand, so ours is drawn smaller than that picture. The offset moves
    // the hand from the middle of the game's picture, in the game hand's units: down onto the pet's head and a little
    // back towards the player.
    private const float HandScale = 0.65f;
    private static readonly Vector2 HandOffset = new(-0.12f, -0.55f);

    private sealed class HandState(PlayerPettingHand hand, PetDefinition pet, float start)
    {
        public PlayerPettingHand Hand { get; } = hand;
        public PetDefinition Pet { get; } = pet;
        public float Start { get; } = start;
        public SpriteRenderer? Overlay { get; set; }
        public RonaldoDive? Dive { get; init; }
    }

    private static readonly Dictionary<IntPtr, HandState> Hands = [];
    private static Material? _plainMaterial;

    [HarmonyPatch(typeof(PlayerPettingHand), nameof(PlayerPettingHand.StartPet))]
    [HarmonyPostfix]
    public static void StartPetPostfix(PlayerPettingHand __instance, PetBehaviour pet)
    {
        Restore(__instance);
        var definition = pet ? Find(pet) : null;
        if (definition == Ronaldo)
        {
            // Start with the hand. The pet's own clip starts six frames later and ends before the splash.
            if (!Hands.Values.Any(state => state.Dive?.Pet == pet))
            {
                Hands[__instance.Pointer] = new HandState(__instance, Ronaldo, Time.time)
                {
                    Dive = new RonaldoDive(pet, Ronaldo.Drop),
                };
            }
        }
        else if (definition is { HandFrames: > 0 })
        {
            Hands[__instance.Pointer] = new HandState(__instance, definition, Time.time);
        }
    }

    [HarmonyPatch(typeof(PlayerPettingHand), nameof(PlayerPettingHand.StopPetting))]
    [HarmonyPostfix]
    public static void StopPettingPostfix(PlayerPettingHand __instance) => Restore(__instance);

    // Release the player's renderers before another animation captures their visibility.
    internal static void StopDive(PlayerControl player)
    {
        foreach (var state in Hands.Values)
        {
            if (state.Dive is { Finished: false } dive && dive.Pet && dive.Pet.TargetPlayer == player)
            {
                dive.Dispose();
            }
        }
    }

    // After the game's hand animation has set its own picture for this frame. The hand that started petting is used
    // as it is: a player has more than one (one on the cosmetics, one on the body).
    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.LateUpdate))]
    [HarmonyPostfix]
    public static void PhysicsLateUpdatePostfix()
    {
        if (Hands.Count == 0 || _handFrame == Time.frameCount)
        {
            return;
        }

        _handFrame = Time.frameCount;
        foreach (var state in Hands.Values.ToList())
        {
            UpdateHand(state);
        }
    }

    private static int _handFrame = -1;

    private static void UpdateHand(HandState state)
    {
        var hand = state.Hand;
        if (!hand)
        {
            state.Dive?.Dispose();
            Hands.Remove(state.Hand.Pointer);
            return;
        }

        var renderer = hand.HandSprite;
        if (!renderer || !hand.gameObject.activeInHierarchy)
        {
            Restore(hand);
            return;
        }

        if (state.Dive is { } dive)
        {
            // Hold the finished state until the hand stops so the fallback cannot restart the kick.
            try
            {
                if (!dive.Finished && !dive.Update(hand, Time.time - state.Start))
                {
                    dive.Dispose();
                }
            }
            catch (Exception e)
            {
                dive.Dispose();
                Warning($"Could not play the Ronaldo dive: {e}");
            }

            return;
        }

        var pet = state.Pet;
        if (pet.HandSprites == null)
        {
            // The size comes from the game's own hand, so wait until it shows one.
            var current = renderer.sprite;
            if (!current)
            {
                return;
            }

            LoadHandFrames(pet, current);
        }

        var index = Mathf.FloorToInt((Time.time - state.Start) * HandFps) % pet.HandSprites!.Length;
        renderer.sprite = pet.HandSprites[index];

        if (pet.OverlaySprites is not { } overlays)
        {
            return;
        }

        var overlay = state.Overlay;
        if (!overlay)
        {
            var holder = new GameObject("LilWindHandOverlay") { layer = renderer.gameObject.layer };
            holder.transform.SetParent(renderer.transform, false);
            holder.transform.localPosition = new Vector3(0f, 0f, -0.001f);
            overlay = state.Overlay = holder.AddComponent<SpriteRenderer>();
            _plainMaterial ??= new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            overlay.sharedMaterial = _plainMaterial;
        }

        overlay!.sortingLayerID = renderer.sortingLayerID;
        overlay.sortingOrder = renderer.sortingOrder + 1;
        overlay.maskInteraction = renderer.maskInteraction;
        overlay.flipX = renderer.flipX;
        overlay.flipY = renderer.flipY;
        overlay.enabled = renderer.enabled;
        overlay.color = new Color(1f, 1f, 1f, renderer.color.a);
        overlay.sprite = overlays[index % overlays.Length];
    }

    // In case the game starts petting without StartPet: while this pet is being petted, the petting player's hands
    // (the cosmetics one and the current body's one) get this pet's hand.
    private static void TrackPettingHands(PetBehaviour pet, PetDefinition definition)
    {
        var player = pet.TargetPlayer;
        if (!player || !player.cosmetics)
        {
            return;
        }

        var cosmetics = player.cosmetics;
        var body = cosmetics.currentBodySprite;
        foreach (var hand in new[] { cosmetics.PettingHand, body != null ? body.PettingHand : null })
        {
            if (!hand)
            {
                continue;
            }

            var known = Hands.TryGetValue(hand!.Pointer, out var state) && state.Pet == definition;
            if (pet.beingPet && hand.gameObject.activeInHierarchy && !known)
            {
                StartPetPostfix(hand, pet);
            }
            else if (!pet.beingPet && known && (state!.Dive == null || !player.petting))
            {
                Restore(hand);
            }
        }
    }

    private static void Restore(PlayerPettingHand hand)
    {
        if (!hand || !Hands.Remove(hand.Pointer, out var state))
        {
            return;
        }

        state.Dive?.Dispose();
        if (state.Overlay)
        {
            state.Overlay!.gameObject.Destroy();
        }
    }

    private static void LoadHandFrames(PetDefinition pet, Sprite gameHand)
    {
        var gameHeight = gameHand.rect.height / gameHand.pixelsPerUnit;
        var pixelsPerUnit = HandPixels / Mathf.Max(0.01f, gameHeight * HandScale);

        // Where the middle of the game's hand is, seen from its pivot.
        var gameCenter = (gameHand.rect.size / 2f - gameHand.pivot) / gameHand.pixelsPerUnit;
        var pivotPixels = HandCenterPixels - (gameCenter + HandOffset) * pixelsPerUnit;

        pet.HandSprites = LoadFrameSet(pet, "hand", pivotPixels, pixelsPerUnit);
        var overlay = $"{Path}.{pet.Id}.overlay_0.png";
        if (TownOfUsPlugin.TouAssembly.GetManifestResourceNames().Contains(overlay))
        {
            pet.OverlaySprites = LoadFrameSet(pet, "overlay", pivotPixels, pixelsPerUnit);
        }
    }

    private static Sprite[] LoadFrameSet(PetDefinition pet, string name, Vector2 pivotPixels, float pixelsPerUnit)
    {
        var frames = new Sprite[pet.HandFrames];
        for (var i = 0; i < frames.Length; i++)
        {
            var texture = SpriteTools.LoadTextureFromResourcePath($"{Path}.{pet.Id}.{name}_{i}.png",
                TownOfUsPlugin.TouAssembly);
            texture.hideFlags = HideFlags.HideAndDontSave;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(pivotPixels.x / texture.width, pivotPixels.y / texture.height), pixelsPerUnit);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            frames[i] = sprite;
        }

        return frames;
    }
}
