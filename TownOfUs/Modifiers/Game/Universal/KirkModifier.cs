using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using TownOfUs.Options.Modifiers;
using UnityEngine;

namespace TownOfUs.Modifiers.Game.Universal;

public sealed class KirkModifier : UniversalGameModifier, IWikiDiscoverable
{
    public override ModifierUiConfiguration Configuration => new(
        TownOfUsColors.Kirk,
        TmpSpriteUtils.CreateSpriteAsset(TouModifierIcons.Kirk,
            "TouMira.Modifier.Universal.Kirk", 1.45f));
    public override string IdPart => "Kirk";
    public override string ModifierName => MiraLocaleManager.Get($"TownOfUsMira.Modifier.{IdPart}");
    public override LoadableAsset<Sprite>? ModifierIcon => TouModifierIcons.Kirk;

    public override ModifierFaction FactionType => ModifierFaction.UniversalPassive;
    public override Color FreeplayFileColor => new Color32(180, 180, 180, 255);

    public override string GetDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Modifier.{IdPart}.TabDescription");
    }

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Modifier.{IdPart}.WikiDescription") + MiscUtils.AppendOptionsText(GetType());
    }

    public List<CustomButtonWikiDescription> Abilities { get; } = [];

    public override int GetAssignmentChance()
    {
        return OptionGroupSingleton<UniversalModifierOptions>.Instance.KirkChance;
    }

    public override int GetAmountPerGame()
    {
        return OptionGroupSingleton<UniversalModifierOptions>.Instance.KirkAmount;
    }

    private readonly Dictionary<int, SpriteRenderer> _faces = [];
    private readonly HashSet<Renderer> _hidden = [];
    private readonly HashSet<int> _visibleBodies = [];

    internal static KirkModifier? Local
    {
        get
        {
            var local = PlayerControl.LocalPlayer;
            return local && ModifierExtensions.ModifierComponents.TryGetValue(local, out var modifiers) && modifiers
                ? modifiers.ActiveModifiers.Find(static modifier => modifier is KirkModifier) as KirkModifier
                : null;
        }
    }

    internal bool Hides(Renderer renderer) => _hidden.Contains(renderer);

    public override void Update()
    {
        if (!Player || !Player.AmOwner)
        {
            return;
        }

        _visibleBodies.Clear();
        foreach (var target in PlayerControl.AllPlayerControls)
        {
            if (target)
            {
                ShowFace(target.cosmetics);
            }
        }

        if (MeetingHud.Instance && MeetingHud.Instance.playerStates != null)
        {
            foreach (var area in MeetingHud.Instance.playerStates)
            {
                if (area && area.PlayerIcon)
                {
                    ShowFace(area.PlayerIcon.cosmetics);
                }
            }
        }

        foreach (var (id, face) in _faces)
        {
            if (face && !_visibleBodies.Contains(id))
            {
                face.enabled = false;
            }
        }
        _hidden.RemoveWhere(renderer => !renderer);
    }

    internal void ShowFace(CosmeticsLayer cosmetics)
    {
        if (!cosmetics || cosmetics.currentBodySprite == null)
        {
            return;
        }

        var body = cosmetics.currentBodySprite.BodySprite;
        if (!body || !body.enabled || !body.gameObject.activeInHierarchy || body.forceRenderingOff ||
            !body.sprite || body.color.a <= 0f)
        {
            return;
        }

        var id = body.GetInstanceID();
        _visibleBodies.Add(id);
        if (!_faces.TryGetValue(id, out var face) || !face)
        {
            face = CreateFace(body);
            _faces[id] = face;
        }

        PlaceFace(body, face, -.01f);
        if (cosmetics.hat)
        {
            Hide(cosmetics.hat.FrontLayer);
            Hide(cosmetics.hat.BackLayer);
        }
        if (cosmetics.visor)
        {
            Hide(cosmetics.visor.Image);
        }
        if (cosmetics.skin)
        {
            Hide(cosmetics.skin.layer);
        }
    }

    // The emote owns its face so the original body can stay hidden and the copy
    // is destroyed with the dance, including on meeting portraits.
    internal static void UpdateEmoteFace(KirkModifier? kirk, SpriteRenderer source, SpriteRenderer body,
        ref SpriteRenderer? face)
    {
        if (kirk != null && kirk._faces.TryGetValue(source.GetInstanceID(), out var original) && original)
        {
            original.enabled = false;
        }

        if (kirk == null || !body.enabled || body.color.a <= 0f)
        {
            if (face)
            {
                face!.enabled = false;
            }
            return;
        }

        if (!face)
        {
            face = CreateFace(body);
        }
        // Between the visor gloss and the moving hands.
        PlaceFace(body, face!, -.0007f);
    }

    private static SpriteRenderer CreateFace(SpriteRenderer body)
    {
        var face = new GameObject("KirkFace").AddComponent<SpriteRenderer>();
        face.transform.SetParent(body.transform, false);
        face.sprite = TouModifierIcons.Kirk.LoadAsset();
        return face;
    }

    private static void PlaceFace(SpriteRenderer body, SpriteRenderer face, float depth)
    {
        // Keep the body and its visibility effects. Never change the network outfit.
        var bounds = body.sprite.bounds;
        var height = bounds.size.y;
        // Center the face over the visor and keep the chin just above the legs.
        var scale = height * 0.90f / face.sprite.bounds.size.y;
        var forward = body.flipX ? -1f : 1f;
        face.transform.localScale = new Vector3(scale, scale, 1f);
        face.transform.localPosition = new Vector3(forward * (bounds.center.x + height * 0.07f),
            bounds.center.y + height * 0.18f, depth);
        face.flipX = body.flipX;
        face.gameObject.layer = body.gameObject.layer;
        face.sortingLayerID = body.sortingLayerID;
        face.sortingOrder = body.sortingOrder;
        face.maskInteraction = body.maskInteraction;
        face.color = body.color;
        face.enabled = true;
    }

    private void Hide(Renderer renderer)
    {
        if (renderer && !renderer.forceRenderingOff)
        {
            renderer.forceRenderingOff = true;
            _hidden.Add(renderer);
        }
    }

    public override void OnDeactivate()
    {
        foreach (var renderer in _hidden)
        {
            if (renderer)
            {
                renderer.forceRenderingOff = false;
            }
        }
        _hidden.Clear();
        foreach (var face in _faces.Values)
        {
            if (face)
            {
                UnityEngine.Object.Destroy(face.gameObject);
            }
        }
        _faces.Clear();
        base.OnDeactivate();
    }
}
