using TownOfUs.Modules;
using UnityEngine;

namespace TownOfUs.AnimationSystem;

/// <summary>One visual replacement for the synchronized petting hand, including the pet's landing.</summary>
internal sealed class RonaldoDive(PetBehaviour pet, float drop) : IDisposable
{
    private const int FrameCount = 44;
    private const float Fps = 20f;
    private static readonly Sprite?[] Right = new Sprite?[FrameCount];
    private static readonly Sprite?[] Left = new Sprite?[FrameCount];
    private readonly List<Renderer> _hidden = [];
    private SpriteRenderer? _scene;
    private SpriteRenderer? _main;
    private PetKick? _kick;
    private float _facing;

    internal PetBehaviour Pet { get; } = pet;
    internal bool Finished { get; private set; }

    private static Sprite Frame(int index, bool left)
    {
        var frames = left ? Left : Right;
        if (frames[index] is { } cached && cached)
        {
            return cached;
        }

        var name = left ? "DiveLeft" : "Dive";
        var sheet = SpriteTools.LoadTextureFromResourcePath($"TownOfUs.Resources.LilWind.Pets.Ronaldo.{name}.png",
            TownOfUsPlugin.TouAssembly);
        sheet.hideFlags = HideFlags.HideAndDontSave;
        // Full rectangles use only UVs. The two sheets need no additional CPU-side pixel buffers.
        if (sheet.isReadable)
        {
            sheet.Apply(false, true);
        }

        // Five columns, top to bottom. Feet at (60, 44) from bottom left. The pet is 100 px tall.
        var rect = new Rect(index % 5 * 400, (8 - index / 5) * 220, 400, 220);
        var frame = Sprite.Create(sheet, rect, new Vector2(.15f, .2f), 100f, 0, SpriteMeshType.FullRect);
        frame.hideFlags = HideFlags.HideAndDontSave;
        frames[index] = frame;
        return frame;
    }

    private void Hide(Renderer renderer)
    {
        if (renderer && !renderer.forceRenderingOff)
        {
            _hidden.Add(renderer);
            renderer.forceRenderingOff = true;
        }
    }

    private void HideHand(PlayerPettingHand hand)
    {
        if (hand)
        {
            Hide(hand.HandSprite);
            Hide(hand.hearts);
        }
    }

    internal bool Update(PlayerPettingHand hand, float seconds)
    {
        if (!Pet || !Pet.gameObject.activeInHierarchy || !Pet.animator || MeetingHud.Instance || ExileController.Instance ||
            seconds >= FrameCount / Fps + .05f)
        {
            return false;
        }

        var player = Pet.TargetPlayer;
        if (!player || !player.cosmetics || player.cosmetics.currentBodySprite == null || player.inVent ||
            player.onLadder || player.inMovingPlat || (player.Data && (player.Data.IsDead || player.Data.Disconnected)) ||
            LilWindEmotes.IsEmoting(player) || PelicanSwallowAnimation.IsPlaying(player))
        {
            return false;
        }

        var body = player.cosmetics.currentBodySprite.BodySprite;
        if (!body || !body.enabled || !body.gameObject.activeInHierarchy || body.color.a <= 0f)
        {
            return false;
        }

        var bounds = body.bounds;
        var scale = bounds.size.y / LilWindEmotes.BodyHeight;
        var parent = Pet.transform.lossyScale;
        if (scale <= 0f || parent.x == 0f || parent.y == 0f)
        {
            return false;
        }

        if (!_scene)
        {
            _main = Pet.animator.GetComponent<SpriteRenderer>();
            if (!_main || _main.forceRenderingOff || body.forceRenderingOff)
            {
                return false;
            }

            var delta = _main.transform.position.x - bounds.center.x;
            var forward = body.flipX ? -1f : 1f;
            _facing = Mathf.Abs(delta) > .01f ? Mathf.Sign(delta) : forward;
            var holder = new GameObject("RonaldoDive") { layer = _main.gameObject.layer };
            holder.transform.SetParent(Pet.transform, false);
            _scene = holder.AddComponent<SpriteRenderer>();
            _scene.flipX = _facing < 0f;
            _scene.sortingLayerID = _main.sortingLayerID;
            _scene.sortingOrder = _main.sortingOrder;
            _scene.maskInteraction = _main.maskInteraction;
            Hide(_main);
            foreach (var shadow in Pet.shadows)
            {
                Hide(shadow);
            }

            HideHand(hand);
            HideHand(player.cosmetics.PettingHand);
            HideHand(player.cosmetics.currentBodySprite.PettingHand);
            _kick = new PetKick(player, _facing);
        }

        if (!_main || !_main!.enabled || _main.color.a <= 0f)
        {
            return false;
        }

        if (seconds < .65f)
        {
            _kick?.Update(seconds);
        }
        else
        {
            _kick?.Dispose();
            _kick = null;
        }

        // Only move the picture. The pet's transform also carries its collider and follow physics.
        var feet = _main.transform.position;
        feet.y -= drop;
        var contact = new Vector3(bounds.center.x + _facing * 1.52f * scale, bounds.center.y - 1.12f * scale, feet.z);
        var blend = Mathf.SmoothStep(0f, 1f, Mathf.Min(seconds / .2f, (FrameCount / Fps - seconds) / .2f));
        _scene!.transform.position = Vector3.Lerp(feet, contact, blend);
        var size = 1.5f * scale;
        _scene.transform.localScale = new Vector3(size / parent.x, size / parent.y, 1f);
        _scene.color = Color.white.SetAlpha(Mathf.Min(body.color.a, _main.color.a));
        _scene.sprite = Frame(Mathf.Min((int)(seconds * Fps), FrameCount - 1), _facing < 0f);
        return true;
    }

    public void Dispose()
    {
        if (Finished)
        {
            return;
        }

        Finished = true;
        _kick?.Dispose();
        foreach (var renderer in _hidden)
        {
            if (renderer)
            {
                renderer.forceRenderingOff = false;
            }
        }

        if (_scene)
        {
            _scene!.enabled = false;
            UnityEngine.Object.Destroy(_scene.gameObject);
        }
    }
}
