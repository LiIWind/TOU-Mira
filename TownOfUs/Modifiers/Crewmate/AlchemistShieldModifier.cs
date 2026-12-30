using TownOfUs.Modules;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Modifiers.Crewmate;

/// <summary>Shield from the Alchemist's Shield potion. It blocks every attack until the next meeting.</summary>
public sealed class AlchemistShieldModifier : BaseShieldModifier
{
    private const int IdleFrames = 24;
    private const int ImpactFrames = 8;
    private static readonly Sprite?[] Frames = new Sprite?[IdleFrames + ImpactFrames];
    private SpriteRenderer? _shield;
    private float _startedAt;
    private float _impactAt = float.NegativeInfinity;

    public override string ModifierName => MiraLocaleManager.Get("TownOfUsMira.Role.AlchemistPotionShield", "Shield");
    public override LoadableAsset<Sprite>? ModifierIcon => LilWindAssets.AlchemistShieldIcon;

    public override void OnActivate()
    {
        _startedAt = Time.time;
        _impactAt = float.NegativeInfinity;
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();
        // A queued potion can miss OnMeetingStart. Mira adds it to ActiveModifiers
        // after OnActivate, so this is the first point at which removal works.
        if (MeetingHud.Instance || ExileController.Instance || !Player || !Player.Data ||
            Player.Data.IsDead || Player.Data.Disconnected)
        {
            RemoveSelf();
        }
    }

    internal void PlayImpact() => _impactAt = Time.time;

    public override void Update()
    {
        if (!Player || !Player.AmOwner || Player != PlayerControl.LocalPlayer) return;

        var body = Player.cosmetics ? Player.cosmetics.currentBodySprite?.BodySprite : null;
        if (!IsVisible || MeetingHud.Instance || ExileController.Instance || !Player.Data ||
            Player.Data.IsDead || Player.Data.Role is not AlchemistRole || !body || !body!.sprite ||
            !body.enabled || body.color.a <= 0f || (body.forceRenderingOff && !LilWindEmotes.IsEmoting(Player)) ||
            Player.IsConcealed())
        {
            if (_shield) _shield!.enabled = false;
            return;
        }

        if (!_shield)
        {
            _shield = new GameObject("AlchemistShield").AddComponent<SpriteRenderer>();
        }

        var shield = _shield!;
        if (shield.transform.parent != body.transform)
        {
            shield.transform.SetParent(body.transform, false);
            shield.gameObject.layer = body.gameObject.layer;
            shield.sortingLayerID = body.sortingLayerID;
            shield.sortingOrder = body.sortingOrder + 1;
            shield.maskInteraction = body.maskInteraction;
        }

        var elapsed = Time.time - _impactAt;
        var index = elapsed < ImpactFrames / 20f
            ? IdleFrames + (int)(elapsed * 20f)
            : (int)((Time.time - _startedAt) * 12f) % IdleFrames;
        var frame = GetFrame(index);
        var bounds = body.sprite.bounds;
        var scale = bounds.size.y * 1.65f / frame.bounds.size.y;
        shield.transform.localScale = new Vector3(scale, scale, 1f);
        shield.transform.localPosition = new Vector3(body.flipX ? -bounds.center.x : bounds.center.x,
            bounds.center.y, -0.01f);
        shield.sprite = frame;
        shield.color = new Color(1f, 1f, 1f, body.color.a);
        shield.enabled = true;
    }

    private static Sprite GetFrame(int index)
    {
        // Four columns, top to bottom. The last two rows contain the impact sequence.
        if (!Frames[index])
        {
            var texture = LilWindAssets.AlchemistShieldFrames.LoadAsset().texture;
            const int size = 256;
            var rect = new Rect(index % 4 * size, texture.height - (index / 4 + 1) * size, size, size);
            var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Frames[index] = sprite;
        }

        return Frames[index]!;
    }

    public override void OnDeactivate()
    {
        if (_shield)
        {
            UnityEngine.Object.Destroy(_shield!.gameObject);
            _shield = null;
        }
    }

    public override void OnDeath(DeathReason reason)
    {
        RemoveSelf();
    }

    public override void OnMeetingStart()
    {
        RemoveSelf();
    }
}
