using System.Collections;
using HarmonyLib;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using Rewired;
using TownOfUs.AnimationSystem;
using TownOfUs.Cosmetics;
using TownOfUs.Modifiers.Game.Universal;
using TownOfUs.Modules.ControlSystem;
using UnityEngine;

namespace TownOfUs.Modules;

[RegisterCustomKeybinds]
public static class LilWindEmoteKeybinds
{
    public static MiraKeybind Floss { get; } = new("Emote: Floss", KeyboardKeyCode.Alpha5);
    public static MiraKeybind OrangeJustice { get; } = new("Emote: Orange Justice", KeyboardKeyCode.Alpha4);
    public static MiraKeybind Twerk { get; } = new("Emote: Twerk", KeyboardKeyCode.Alpha3);
    public static MiraKeybind SixSeven { get; } = new("Emote: 67", KeyboardKeyCode.Alpha6);
    public static MiraKeybind Griddy { get; } = new("Emote: Griddy", KeyboardKeyCode.Alpha7);
    public static MiraKeybind TakeTheL { get; } = new("Emote: Take the L", KeyboardKeyCode.Alpha8);
    public static MiraKeybind Neymar { get; } = new("Emote: Neymar", KeyboardKeyCode.Alpha9);
    public static MiraKeybind Dab { get; } = new("Emote: Dab", KeyboardKeyCode.Alpha0);

    /// <summary>Hold to open the emote wheel, release over an emote to play it.</summary>
    public static MiraKeybind Wheel { get; } = new("Emote wheel", KeyboardKeyCode.B);
}

public enum LilWindEmote : byte
{
    SixSeven = 0,
    Griddy = 1,
    TakeTheL = 2,
    Neymar = 3,
    Dab = 4,
    Floss = 5,
    OrangeJustice = 6,
    Twerk = 7,
}

/// <summary>
/// Emotes: the player stops and plays an animation that everyone sees, until it is stopped.
/// Moving cancels it, like petting a pet; choosing the same emote again stops it, and another emote switches to it. Ghosts can emote too (only other ghosts see it), and in a meeting the emote
/// plays on the player's portrait.
/// </summary>
[HarmonyPatch]
public static class LilWindEmotes
{
    private const string Path = "TownOfUs.Resources.LilWind.Emotes";
    private const float Ppu = 100f;

    // Sprite sizes in world units at Ppu (the front body image is 232x256).
    internal const float BodyHeight = 2.56f;

    private static readonly LoadableAsset<Sprite> DabFrames =
        new LoadableResourceAsset($"{Path}.DabFrames.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> DabGloss =
        new LoadableResourceAsset($"{Path}.DabGloss.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly Sprite?[] DabBodies = new Sprite?[50];
    private static readonly Sprite?[] DabReflections = new Sprite?[100];

    private static readonly LoadableAsset<Sprite> DabHands =
        new LoadableResourceAsset($"{Path}.DabHands.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static Sprite? _dabClosed;
    private static Sprite? _dabOpen;

    private static readonly LoadableAsset<Sprite> OrangeJusticeHands =
        new LoadableResourceAsset($"{Path}.OrangeJusticeHands.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> OrangeJusticeIcon =
        new LoadableResourceAsset($"{Path}.OrangeJusticeIcon.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> OrangeJusticeShine =
        new LoadableResourceAsset($"{Path}.OrangeJusticeShine.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> TwerkFrames =
        new LoadableResourceAsset($"{Path}.TwerkFrames.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> TwerkIcon =
        new LoadableResourceAsset($"{Path}.TwerkIcon.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> TwerkShine =
        new LoadableResourceAsset($"{Path}.TwerkShine.png", TownOfUsPlugin.TouAssembly, Ppu);

    internal static readonly LoadableAsset<Sprite> Torso =
        new LoadableResourceAsset($"{Path}.EmoteTorso.png", TownOfUsPlugin.TouAssembly, Ppu);

    internal static readonly LoadableAsset<Sprite> FrontBody =
        new LoadableResourceAsset($"{Path}.EmoteFrontBody.png", TownOfUsPlugin.TouAssembly, Ppu);

    internal static readonly LoadableAsset<Sprite> FrontHighlight =
        new LoadableResourceAsset($"{Path}.EmoteFrontHighlight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> HandLeft =
        new LoadableResourceAsset($"{Path}.EmoteHandLeft.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> HandRight =
        new LoadableResourceAsset($"{Path}.EmoteHandRight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> FlossFist =
        new LoadableResourceAsset($"{Path}.FlossFist.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> FlossIcon =
        new LoadableResourceAsset($"{Path}.FlossIcon.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> FlossShine =
        new LoadableResourceAsset($"{Path}.FlossShine.png", TownOfUsPlugin.TouAssembly, Ppu);

    internal static readonly LoadableAsset<Sprite> SideBody =
        new LoadableResourceAsset($"{Path}.GriddyBody.png", TownOfUsPlugin.TouAssembly, Ppu);

    internal static readonly LoadableAsset<Sprite> SideGloss =
        new LoadableResourceAsset($"{Path}.GriddyGloss.png", TownOfUsPlugin.TouAssembly, Ppu);

    internal static readonly LoadableAsset<Sprite> TakeLLeg =
        new LoadableResourceAsset($"{Path}.TakeLLeg.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> SideLeg =
        new LoadableResourceAsset($"{Path}.GriddyLeg.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> GriddyHands =
        new LoadableResourceAsset($"{Path}.GriddyHands.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly Sprite?[] NearHands = new Sprite?[7];
    private static readonly Sprite?[] FarHands = new Sprite?[7];

    private static readonly LoadableAsset<Sprite> TakeLHands =
        new LoadableResourceAsset($"{Path}.TakeLHands.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static Sprite? _takeLFist;
    private static Sprite? _takeLSign;

    // Neymar: thumbs in the ears with the fingers spread (A) and wiggling (B), and the tongue out.
    private static readonly LoadableAsset<Sprite> TauntHandA =
        new LoadableResourceAsset($"{Path}.EmoteTauntHandA.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> TauntHandB =
        new LoadableResourceAsset($"{Path}.EmoteTauntHandB.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> Tongue =
        new LoadableResourceAsset($"{Path}.EmoteTongue.png", TownOfUsPlugin.TouAssembly, Ppu);

    /// <summary>The emotes in the order of the wheel, clockwise from the top.</summary>
    public static readonly LilWindEmote[] All =
        [LilWindEmote.SixSeven, LilWindEmote.Griddy, LilWindEmote.TakeTheL, LilWindEmote.Neymar, LilWindEmote.Dab, LilWindEmote.Floss, LilWindEmote.OrangeJustice, LilWindEmote.Twerk];

    private static readonly LoadableAsset<Sprite> IconHighlight =
        new LoadableResourceAsset($"{Path}.EmoteIconHighlight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconSixSeven =
        new LoadableResourceAsset($"{Path}.EmoteIconSixSevenBase.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconGriddy =
        new LoadableResourceAsset($"{Path}.EmoteIconGriddyBase.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconGriddyFront =
        new LoadableResourceAsset($"{Path}.EmoteIconGriddyFront.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconTakeTheL =
        new LoadableResourceAsset($"{Path}.EmoteIconTakeLBase.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconTakeTheLHighlight =
        new LoadableResourceAsset($"{Path}.EmoteIconTakeLHighlight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconNeymar =
        new LoadableResourceAsset($"{Path}.EmoteIconTauntBase.png", TownOfUsPlugin.TouAssembly, Ppu);

    // The tongue, in its own colours, drawn over the icon.
    private static readonly LoadableAsset<Sprite> IconNeymarTongue =
        new LoadableResourceAsset($"{Path}.EmoteIconTauntHighlight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconDab =
        new LoadableResourceAsset($"{Path}.EmoteIconDabBase.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconDabHighlight =
        new LoadableResourceAsset($"{Path}.EmoteIconDabHighlight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly HashSet<byte> Running = [];
    private static readonly HashSet<byte> StopRequested = [];
    private static readonly Dictionary<byte, LilWindEmote> Current = [];
    private static readonly Dictionary<byte, LilWindEmote> Pending = [];
    private static bool _registered;

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Start))]
    [HarmonyPostfix]
    public static void RegisterKeybinds()
    {
        if (_registered)
        {
            return;
        }

        _registered = true;
        LilWindEmoteKeybinds.Floss.OnActivate(() => TryStart(LilWindEmote.Floss));
        LilWindEmoteKeybinds.OrangeJustice.OnActivate(() => TryStart(LilWindEmote.OrangeJustice));
        LilWindEmoteKeybinds.Twerk.OnActivate(() => TryStart(LilWindEmote.Twerk));
        LilWindEmoteKeybinds.SixSeven.OnActivate(() => TryStart(LilWindEmote.SixSeven));
        LilWindEmoteKeybinds.Griddy.OnActivate(() => TryStart(LilWindEmote.Griddy));
        LilWindEmoteKeybinds.TakeTheL.OnActivate(() => TryStart(LilWindEmote.TakeTheL));
        LilWindEmoteKeybinds.Neymar.OnActivate(() => TryStart(LilWindEmote.Neymar));
        LilWindEmoteKeybinds.Dab.OnActivate(() => TryStart(LilWindEmote.Dab));
    }

    public static bool IsEmoting(PlayerControl player)
    {
        return player && Running.Contains(player.PlayerId);
    }

    public static LilWindEmote? GetCurrent(PlayerControl player)
    {
        if (!player)
        {
            return null;
        }

        // Several RPCs can arrive before the previous dance has reached its finally block.
        // A pending stop with no replacement means the next selection starts a new dance.
        var selected = StopRequested.Contains(player.PlayerId) ? Pending : Current;
        return selected.TryGetValue(player.PlayerId, out var emote) ? emote : null;
    }

    public static string GetName(LilWindEmote emote) => emote switch
    {
        LilWindEmote.SixSeven => "67",
        LilWindEmote.Griddy => "Griddy",
        LilWindEmote.TakeTheL => "Take the L",
        LilWindEmote.Neymar => "Neymar",
        LilWindEmote.OrangeJustice => "Orange Justice",
        LilWindEmote.Twerk => "Twerk",
        LilWindEmote.Dab => "Dab",
        LilWindEmote.Floss => "Floss",
        _ => emote.ToString(),
    };

    /// <summary>
    /// The picture of the emote for the wheel: the part drawn in the player's colours, the visor shine over it,
    /// and an optional part in the player's colours in front of the shine.
    /// </summary>
    public static (Sprite Back, Sprite Shine, Sprite? Front) GetIcon(LilWindEmote emote) => emote switch
    {
        LilWindEmote.Griddy => (IconGriddy.LoadAsset(), IconHighlight.LoadAsset(), IconGriddyFront.LoadAsset()),
        LilWindEmote.TakeTheL => (IconTakeTheL.LoadAsset(), IconTakeTheLHighlight.LoadAsset(), null),
        LilWindEmote.Neymar => (IconNeymar.LoadAsset(), IconNeymarTongue.LoadAsset(), null),
        LilWindEmote.Floss => (FlossIcon.LoadAsset(), FlossShine.LoadAsset(), null),
        LilWindEmote.OrangeJustice => (OrangeJusticeIcon.LoadAsset(), OrangeJusticeShine.LoadAsset(), null),
        LilWindEmote.Twerk => (TwerkIcon.LoadAsset(), TwerkShine.LoadAsset(), null),
        LilWindEmote.Dab => (IconDab.LoadAsset(), IconDabHighlight.LoadAsset(), null),
        _ => (IconSixSeven.LoadAsset(), IconHighlight.LoadAsset(), null),
    };

    /// <summary>
    /// Who the local player's emotes go to: themselves, or the player they are controlling as the Puppeteer.
    /// </summary>
    public static PlayerControl? GetEmoteTarget()
    {
        var local = PlayerControl.LocalPlayer;
        if (local && PuppeteerControlState.TryGetControlledBy(local.PlayerId, out var controlledId))
        {
            var controlled = GameData.Instance ? GameData.Instance.GetPlayerById(controlledId)?.Object : null;
            if (controlled)
            {
                return controlled;
            }
        }

        return local;
    }

    /// <summary>Whether the local player can emote now, on themselves or on the player they control.</summary>
    public static bool CanEmoteNow()
    {
        var target = GetEmoteTarget();
        return target == PlayerControl.LocalPlayer ? CanStart(target) : CanPuppetStart(target);
    }

    /// <summary>Plays the emote, or stops it when it is already playing, or switches to it from another one.</summary>
    public static void TryStart(LilWindEmote emote)
    {
        var local = PlayerControl.LocalPlayer;
        var target = GetEmoteTarget();
        if (target && target != local)
        {
            if (CanPuppetStart(target))
            {
                RpcPuppetEmote(local, target!.PlayerId, (byte)emote);
            }

            return;
        }

        if (!CanStart(local))
        {
            return;
        }

        RpcEmote(local, (byte)emote);
    }

    // The controlled player cannot move by themselves, so only the place they are in matters.
    private static bool CanPuppetStart(PlayerControl? target)
    {
        return target && target!.Data && !target.Data.Disconnected && !target.Data.IsDead && !MeetingHud.Instance &&
               !ExileController.Instance && !target.inVent && !target.walkingToVent && !target.onLadder &&
               !target.inMovingPlat && !(HudManager.InstanceExists && HudManager.Instance.Chat &&
                                         HudManager.Instance.Chat.IsOpenOrOpening);
    }

    /// <summary>The Puppeteer makes the player they control play an emote.</summary>
    [MethodRpc((uint)TownOfUsRpc.LilWindPuppetEmote)]
    public static void RpcPuppetEmote(PlayerControl puppeteer, byte controlledId, byte emote)
    {
        if (!puppeteer || !PuppeteerControlState.IsControlled(controlledId, out var controllerId) ||
            controllerId != puppeteer.PlayerId)
        {
            return;
        }

        var controlled = GameData.Instance ? GameData.Instance.GetPlayerById(controlledId)?.Object : null;
        if (controlled)
        {
            HandleEmote(controlled!, emote);
        }
    }

    public static bool CanStart(PlayerControl? player)
    {
        if (!player || !player!.Data || player.Data.Disconnected || ExileController.Instance ||
            Minigame.Instance || (HudManager.InstanceExists && HudManager.Instance.Chat &&
                                  HudManager.Instance.Chat.IsOpenOrOpening))
        {
            return false;
        }

        if (MeetingHud.Instance)
        {
            return !player.Data.IsDead && IsMeetingOpen() && GetMeetingIcon(player);
        }

        return player.CanMove && !player.inVent && !player.walkingToVent && !player.onLadder && !player.inMovingPlat;
    }

    private static bool IsMeetingOpen()
    {
        return MeetingHud.Instance && MeetingHud.Instance.CurrentState is MeetingHud.MeetingStates.Discussion
            or MeetingHud.MeetingStates.NotVoted or MeetingHud.MeetingStates.Voted;
    }

    private static PoolablePlayer? GetMeetingIcon(PlayerControl player)
    {
        if (!MeetingHud.Instance)
        {
            return null;
        }

        var area = MeetingHud.Instance.playerStates.FirstOrDefault(x => x && x.PlayerId == player.PlayerId);
        return area && area!.PlayerIcon && area.PlayerIcon.gameObject.activeInHierarchy ? area.PlayerIcon : null;
    }

    private static bool MustStop(PlayerControl player, bool inMeeting, bool wasDead, PoolablePlayer? icon)
    {
        if (!player || !player.Data || player.Data.Disconnected || player.Data.IsDead != wasDead ||
            StopRequested.Contains(player.PlayerId))
        {
            return true;
        }

        if (inMeeting)
        {
            return !IsMeetingOpen() || !icon || !icon!.gameObject.activeInHierarchy;
        }

        return PelicanSwallowAnimation.IsPlaying(player) || MeetingHud.Instance || ExileController.Instance ||
               player.inVent || player.walkingToVent ||
               player.onLadder || player.inMovingPlat;
    }

    [MethodRpc((uint)TownOfUsRpc.LilWindEmote)]
    public static void RpcEmote(PlayerControl player, byte emote)
    {
        HandleEmote(player, emote);
    }

    private static void HandleEmote(PlayerControl player, byte emote)
    {
        if (!player || !player.Data || !Enum.IsDefined(typeof(LilWindEmote), emote))
        {
            return;
        }

        var chosen = (LilWindEmote)emote;
        if (IsEmoting(player))
        {
            // The same emote again stops it; another one takes over once this one has ended.
            if (GetCurrent(player) == chosen)
            {
                Pending.Remove(player.PlayerId);
            }
            else
            {
                Pending[player.PlayerId] = chosen;
            }

            StopRequested.Add(player.PlayerId);
            return;
        }

        Begin(player, chosen);
    }

    private static void Begin(PlayerControl player, LilWindEmote emote)
    {
        // In a meeting only the living, on their portrait.
        var icon = MeetingHud.Instance ? GetMeetingIcon(player) : null;
        if (MeetingHud.Instance && (player.Data.IsDead || !icon))
        {
            return;
        }

        LilWindPets.StopDive(player);
        StopRequested.Remove(player.PlayerId);
        Running.Add(player.PlayerId);
        Current[player.PlayerId] = emote;
        Coroutines.Start(CoEmote(player, emote, icon));
    }

    [MethodRpc((uint)TownOfUsRpc.LilWindEmoteStop)]
    public static void RpcStopEmote(PlayerControl player)
    {
        if (player)
        {
            StopLocal(player);
        }
    }

    internal static void StopLocal(PlayerControl player)
    {
        Pending.Remove(player.PlayerId);
        if (IsEmoting(player))
        {
            StopRequested.Add(player.PlayerId);
        }
    }

    internal static List<Renderer> OutfitRenderers(CosmeticsLayer cosmetics)
    {
        var renderers = new List<Renderer> { cosmetics.currentBodySprite.BodySprite };
        if (cosmetics.skin && cosmetics.skin.layer)
        {
            renderers.Add(cosmetics.skin.layer);
        }

        if (cosmetics.visor && cosmetics.visor.Image)
        {
            renderers.Add(cosmetics.visor.Image);
        }

        if (cosmetics.hat)
        {
            foreach (var renderer in cosmetics.hat.GetComponentsInChildren<Renderer>(true))
            {
                renderers.Add(renderer);
            }
        }

        return renderers;
    }

    private static IEnumerator CoEmote(PlayerControl player, LilWindEmote emote, PoolablePlayer? icon)
    {
        var playerId = player.PlayerId;
        var inMeeting = icon != null;
        var wasDead = player.Data.IsDead;
        var cosmetics = inMeeting ? icon!.cosmetics : player.cosmetics;
        var parent = inMeeting ? icon!.transform : player.transform;
        var bodySprite = cosmetics.currentBodySprite.BodySprite;

        var root = new GameObject("LilWindEmote");
        root.transform.SetParent(parent, false);
        root.layer = bodySprite.gameObject.layer;

        var hidden = OutfitRenderers(cosmetics);
        var kirk = KirkModifier.Local;
        // Keep the original layers available if KIRK is removed during the dance.
        hidden.RemoveAll(r => !r || (r.forceRenderingOff && kirk?.Hides(r) != true));
        try
        {
            // Use the same art for the world and the masked portraits. Resolve all sprites once per dance.
            var dab = emote == LilWindEmote.Dab;
            var canFaceFront = dab || emote is LilWindEmote.Neymar or LilWindEmote.SixSeven;
            var rearView = emote == LilWindEmote.Twerk;
            var (left, right, altLeft, altRight) = HandSprites(emote);
            var body = NewRenderer("Body", root.transform, SideBody.LoadAsset());
            SpriteRenderer? kirkFace = null;
            var highlight = NewRenderer("Highlight", root.transform, SideGloss.LoadAsset());
            var kick = emote == LilWindEmote.TakeTheL;
            var leg = (kick ? TakeLLeg : SideLeg).LoadAsset();
            var leftLeg = NewRenderer("LeftLeg", root.transform, leg);
            var rightLeg = NewRenderer("RightLeg", root.transform, leg);
            var outfit = rearView ? null : new GriddyOutfit(hidden, bodySprite, body.transform);
            // The rear view has no outfit, but must respect a body hidden before the emote started.
            var bodyVisible = outfit?.BodyVisible ?? !bodySprite.forceRenderingOff;
            var leftHand = NewRenderer("LeftHand", root.transform, left);
            var rightHand = NewRenderer("RightHand", root.transform, right);
            var tongue = emote == LilWindEmote.Neymar
                ? NewRenderer("Tongue", root.transform, Tongue.LoadAsset())
                : null;

            var renderers = new List<SpriteRenderer>(7) { body, leftLeg, rightLeg, leftHand, rightHand };
            var material = bodySprite.sharedMaterial;
            foreach (var renderer in renderers)
            {
                renderer.sharedMaterial = material;
            }

            // The visor reflection and tongue keep their own colours.
            renderers.Add(highlight);
            if (tongue)
            {
                renderers.Add(tongue!);
            }

            foreach (var renderer in renderers)
            {
                renderer.sortingLayerID = bodySprite.sortingLayerID;
                renderer.sortingOrder = bodySprite.sortingOrder;
                renderer.maskInteraction = bodySprite.maskInteraction;
            }

            var fingers = 0;
            // The rear view has its own outline, including the legs and backpack.
            if (rearView)
            {
                foreach (var renderer in renderers)
                {
                    renderer.enabled = renderer == body;
                }
            }

            var wasSide = !rearView;
            var wasLeftAlternate = false;
            var wasRightAlternate = false;
            var time = 0f;
            Vector2 startPosition = player.transform.position;

            while (root && bodySprite && !MustStop(player, inMeeting, wasDead, icon))
            {
                // The one who moves the player decides when moving cancels it: the owner, or the Puppeteer controlling
                // them. Everyone else follows the stop message.
                if (!inMeeting && time > 0.15f && DecidesMovement(player) &&
                    ((player.MyPhysics && player.MyPhysics.body && player.MyPhysics.body.velocity.sqrMagnitude > 0.01f) ||
                     ((Vector2)player.transform.position - startPosition).sqrMagnitude > 0.05f * 0.05f))
                {
                    RpcStopEmote(player);
                    break;
                }

                foreach (var renderer in hidden)
                {
                    if (renderer)
                    {
                        renderer.forceRenderingOff = true;
                    }
                }

                // Follow the real body: its size, its place, and whether it can be seen (Swooper, Shy...).
                var bounds = bodySprite.bounds;
                var scale = bounds.size.y / BodyHeight;
                var tint = bodySprite.color;
                var alpha = bodySprite.enabled && bodySprite.gameObject.activeInHierarchy ? tint.a : 0f;
                if (!bodyVisible || scale <= 0f)
                {
                    alpha = 0f;
                }

                // A ghost is seen only by the dead.
                var local = PlayerControl.LocalPlayer;
                if (!inMeeting && wasDead && !player.AmOwner && (!local || !local.Data || !local.Data.IsDead))
                {
                    alpha = 0f;
                }

                // Outfits fit the side silhouette. Keep the original front animation when undressed.
                kirk = KirkModifier.Local;
                var side = !rearView && (!canFaceFront || kirk != null || outfit!.HasVisibleLayers);
                if (side != wasSide)
                {
                    leftLeg.enabled = rightLeg.enabled = side;
                    leftHand.enabled = rightHand.enabled = side || !dab;
                    body.flipX = false;
                    if (side || !dab)
                    {
                        body.sprite = (side ? SideBody : FrontBody).LoadAsset();
                        highlight.sprite = (side ? SideGloss : FrontHighlight).LoadAsset();
                    }
                    else
                    {
                        Place(body, new EmotePart(0f, 0f), 0f);
                        Place(highlight, new EmotePart(0f, .45f), -.0005f);
                    }

                    wasSide = side;
                }

                var facing = side && bodySprite.flipX ? -1f : 1f;
                // The backpack shifts the centre of the side silhouette 10 px behind the hips.
                var offset = side ? .10f * facing * scale : 0f;
                root.transform.position = new Vector3(bounds.center.x + offset, bounds.center.y,
                    bodySprite.transform.position.z - 0.0001f);
                var parentScale = parent.lossyScale;
                root.transform.localScale = new Vector3(facing * scale / parentScale.x, scale / parentScale.y, 1f);

                if (rearView)
                {
                    body.sprite = TwerkFrame(time);
                    body.flipX = bodySprite.flipX;
                    body.sharedMaterial = bodySprite.sharedMaterial;
                    body.gameObject.layer = bodySprite.gameObject.layer;
                    body.color = bodySprite.color.SetAlpha(alpha);
                    KirkModifier.UpdateEmoteFace(kirk, bodySprite, body, ref kirkFace);
                    time += Time.deltaTime;
                    yield return null;
                    continue;
                }

                // The original front Dab has both gloves baked into the body atlas.
                var bakedDab = dab && !side;
                var pose = bakedDab ? default : EmotePose.Sample(emote, time, side);
                var handZ = outfit!.Follow(root.transform, scale, facing, kirk == null ? alpha : 0f,
                    leftHand, rightHand, pose);
                if (bakedDab)
                {
                    AnimateDab(time, body, highlight);
                }
                else
                {
                    Place(body, pose.Body, 0f);
                    Place(highlight, pose.Body, -.0005f);
                    if (side)
                    {
                        // The back kick crosses in front of the backpack.
                        Place(leftLeg, pose.LeftLeg, kick ? -.0003f : .0005f);
                        Place(rightLeg, pose.RightLeg, kick ? -.0002f : .0006f);
                    }

                    Place(leftHand, pose.LeftHand, pose.LeftBehind ? .002f : handZ - .0001f);
                    Place(rightHand, pose.RightHand, pose.RightBehind ? .002f : handZ);
                    if (tongue)
                    {
                        tongue!.sortingOrder = leftHand.sortingOrder;
                        Place(tongue, pose.Tongue, handZ + .0002f);
                    }

                    if (emote == LilWindEmote.OrangeJustice && pose.Fingers != fingers)
                    {
                        fingers = pose.Fingers;
                        leftHand.sprite = rightHand.sprite = OrangeHand(fingers);
                    }
                    else if (emote == LilWindEmote.Griddy && pose.Fingers != fingers)
                    {
                        fingers = pose.Fingers;
                        leftHand.sprite = NearHands[fingers];
                        rightHand.sprite = FarHands[fingers];
                    }
                }

                if (pose.LeftAlternate != wasLeftAlternate)
                {
                    leftHand.sprite = pose.LeftAlternate ? altLeft : left;
                    wasLeftAlternate = pose.LeftAlternate;
                }

                if (pose.RightAlternate != wasRightAlternate)
                {
                    rightHand.sprite = pose.RightAlternate ? altRight : right;
                    wasRightAlternate = pose.RightAlternate;
                }

                // Disguises can change the material mid-stride. The visor gloss stays untinted.
                var currentMaterial = bodySprite.sharedMaterial;
                var layer = bodySprite.gameObject.layer;
                foreach (var renderer in renderers)
                {
                    renderer.gameObject.layer = layer;
                    var tinted = renderer != highlight && renderer != tongue;
                    if (tinted && currentMaterial != material)
                    {
                        renderer.sharedMaterial = currentMaterial;
                    }

                    renderer.color = (tinted ? tint : renderer.color).SetAlpha(alpha);
                }

                KirkModifier.UpdateEmoteFace(kirk, bodySprite, body, ref kirkFace);
                material = currentMaterial;
                time += Time.deltaTime;
                yield return null;
            }
        }
        finally
        {
            foreach (var renderer in hidden)
            {
                if (renderer)
                {
                    renderer.forceRenderingOff = false;
                }
            }

            if (root)
            {
                UnityEngine.Object.Destroy(root);
            }

            Running.Remove(playerId);
            StopRequested.Remove(playerId);
            Current.Remove(playerId);
            KirkModifier.Local?.ShowFace(cosmetics);
        }

        if (Pending.Remove(playerId, out var next) && player && player.Data && !player.Data.Disconnected)
        {
            Begin(player, next);
        }
    }

    private static bool DecidesMovement(PlayerControl player)
    {
        var local = PlayerControl.LocalPlayer;
        if (PuppeteerControlState.IsControlled(player.PlayerId, out var controllerId))
        {
            return local && controllerId == local.PlayerId;
        }

        return player.AmOwner;
    }

    private static readonly Sprite?[] OrangeFrames = new Sprite?[3];

    private static Sprite OrangeHand(int index) =>
        Slice(ref OrangeFrames[index], OrangeJusticeHands, new Rect(index * 96, 0, 96, 96));

    private static readonly Sprite?[] RearFrames = new Sprite?[24];

    private static Sprite TwerkFrame(float time)
    {
        // The reference repeats after 23 ticks at 60 Hz. The atlas is packed top to bottom.
        var index = (int)(time * (60f * RearFrames.Length / 23f)) % RearFrames.Length;
        return Slice(ref RearFrames[index], TwerkFrames, new Rect(index % 6 * 256, (3 - index / 6) * 256, 256, 256));
    }

    // Each slice reuses its source texture.
    private static Sprite Slice(ref Sprite? cached, LoadableAsset<Sprite> art, Rect rect)
    {
        if (!cached)
        {
            cached = Sprite.Create(art.LoadAsset().texture, rect, new Vector2(.5f, .5f), Ppu, 0, SpriteMeshType.FullRect);
            cached.hideFlags = HideFlags.HideAndDontSave;
        }

        return cached!;
    }

    internal static Sprite TakeLFist => Slice(ref _takeLFist, TakeLHands, new Rect(0, 128, 128, 128));

    private static (Sprite Left, Sprite Right, Sprite? AltLeft, Sprite? AltRight) HandSprites(LilWindEmote emote) =>
        emote switch
        {
            LilWindEmote.Griddy => GriddyHandSprites(),
            LilWindEmote.TakeTheL => (TakeLFist,
                Slice(ref _takeLSign, TakeLHands, new Rect(0, 0, 128, 128)), null, null),
            LilWindEmote.Neymar => (TauntHandA.LoadAsset(), TauntHandB.LoadAsset(),
                TauntHandB.LoadAsset(), TauntHandA.LoadAsset()),
            LilWindEmote.Dab => DabHandSprites(),
            LilWindEmote.Floss => (FlossFist.LoadAsset(), FlossFist.LoadAsset(), null, null),
            LilWindEmote.OrangeJustice => (OrangeHand(0), OrangeHand(0), null, null),
            _ => (HandLeft.LoadAsset(), HandRight.LoadAsset(), null, null),
        };

    private static (Sprite, Sprite, Sprite?, Sprite?) DabHandSprites()
    {
        var closed = Slice(ref _dabClosed, DabHands, new Rect(0, 0, 96, 96));
        var open = Slice(ref _dabOpen, DabHands, new Rect(96, 0, 96, 96));
        return (closed, closed, open, open);
    }

    private static (Sprite, Sprite, Sprite?, Sprite?) GriddyHandSprites()
    {
        // The near hand is on the top row. Unity texture coordinates start in the lower left.
        for (var i = 0; i < NearHands.Length; i++)
        {
            Slice(ref NearHands[i], GriddyHands, new Rect(i * 128, 128, 128, 128));
            Slice(ref FarHands[i], GriddyHands, new Rect(i * 128, 0, 128, 128));
        }

        return (NearHands[0]!, FarHands[0]!, null, null);
    }

    private static void AnimateDab(float time, SpriteRenderer body, SpriteRenderer highlight)
    {
        // Each side lasts 72 ticks at 60 Hz. Ticks 24 through 46 share the held pose.
        var tick = (int)(time * 60f) % 144;
        var phase = tick % 72;
        var frame = phase <= 24 ? phase : Math.Max(24, phase - 22);
        body.flipX = tick >= 72;
        body.sprite = Slice(ref DabBodies[frame], DabFrames,
            new Rect(frame % 7 * 280, (7 - frame / 7) * 256, 280, 256));

        // The glint stays on the lit side of the visor and is masked by the moving glove.
        var gloss = body.flipX ? frame + 50 : frame;
        highlight.sprite = Slice(ref DabReflections[gloss], DabGloss,
            new Rect(gloss % 10 * 192, (9 - gloss / 10) * 80, 192, 80));
    }

    internal static void Place(SpriteRenderer renderer, EmotePart part, float z, float offsetX = 0f, float offsetY = 0f)
    {
        var transform = renderer.transform;
        var center = part.Point(offsetX, offsetY);
        transform.localPosition = new Vector3(center.X, center.Y, z);
        transform.localRotation = Quaternion.Euler(0f, 0f, part.Angle);
        transform.localScale = new Vector3(part.Width, part.Height, 1f);
    }

    internal static SpriteRenderer NewRenderer(string name, Transform parent, Sprite sprite)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.layer = parent.gameObject.layer;
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        return renderer;
    }
}
