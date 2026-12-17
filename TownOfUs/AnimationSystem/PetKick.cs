using TownOfUs.Modules;
using UnityEngine;

namespace TownOfUs.AnimationSystem;

/// <summary>One short kick on the side-view emote rig, leaving the player and pet physics alone.</summary>
internal sealed class PetKick : IDisposable
{
    private readonly float _facing;
    private readonly Transform _root;
    private readonly List<Renderer> _hidden;
    private readonly SpriteRenderer _source;
    private readonly SpriteRenderer _torso;
    private readonly SpriteRenderer _gloss;
    private readonly SpriteRenderer _back;
    private readonly SpriteRenderer _front;
    private readonly SpriteRenderer _near;
    private readonly SpriteRenderer _far;
    private readonly SpriteRenderer[] _suit;
    private readonly GriddyOutfit _outfit;

    internal PetKick(PlayerControl player, float facing)
    {
        _facing = facing;
        _source = player.cosmetics.currentBodySprite.BodySprite;
        _hidden = LilWindEmotes.OutfitRenderers(player.cosmetics);
        _hidden.RemoveAll(r => !r || r.forceRenderingOff);
        _root = new GameObject("PetKick").transform;
        _root.SetParent(player.transform, false);
        _root.gameObject.SetActive(false);
        try
        {
            var leg = LilWindEmotes.TakeLLeg.LoadAsset();
            var fist = LilWindEmotes.TakeLFist;
            _torso = LilWindEmotes.NewRenderer("Body", _root, LilWindEmotes.SideBody.LoadAsset());
            _gloss = LilWindEmotes.NewRenderer("Gloss", _root, LilWindEmotes.SideGloss.LoadAsset());
            _back = LilWindEmotes.NewRenderer("BackLeg", _root, leg);
            _front = LilWindEmotes.NewRenderer("FrontLeg", _root, leg);
            _near = LilWindEmotes.NewRenderer("NearHand", _root, fist);
            _far = LilWindEmotes.NewRenderer("FarHand", _root, fist);
            _far.flipX = true;
            _suit = [_torso, _back, _front, _near, _far];
            foreach (var part in _suit.Append(_gloss))
            {
                part.sortingLayerID = _source.sortingLayerID;
                part.sortingOrder = _source.sortingOrder;
                part.maskInteraction = _source.maskInteraction;
            }

            _outfit = new GriddyOutfit(_hidden, _source, _torso.transform);
            if (!_outfit.BodyVisible)
            {
                _hidden.Clear();
            }
        }
        catch
        {
            UnityEngine.Object.Destroy(_root.gameObject);
            throw;
        }
    }

    internal void Update(float seconds)
    {
        if (!_root || !_source || !_outfit.BodyVisible)
        {
            Dispose();
            return;
        }

        var bounds = _source.bounds;
        var scale = bounds.size.y / LilWindEmotes.BodyHeight;
        var parent = _root.parent.lossyScale;
        var tint = _source.color;
        var visible = _source.enabled && _source.gameObject.activeInHierarchy && tint.a > 0f &&
                      scale > 0f && parent.x != 0f && parent.y != 0f;
        _root.gameObject.SetActive(visible);
        if (!visible)
        {
            return;
        }

        foreach (var renderer in _hidden)
        {
            if (renderer)
            {
                renderer.forceRenderingOff = true;
            }
        }

        var layer = _source.gameObject.layer;
        var material = _source.sharedMaterial;
        foreach (var part in _suit)
        {
            part.gameObject.layer = layer;
            part.sharedMaterial = material;
            part.color = tint;
        }

        _gloss.gameObject.layer = layer;
        _gloss.color = new Color(1f, 1f, 1f, tint.a);
        var pose = Sample(seconds);
        LilWindEmotes.Place(_torso, pose.Body, 0f);
        LilWindEmotes.Place(_gloss, pose.Body, -.0005f);
        LilWindEmotes.Place(_back, pose.LeftLeg, -.0003f);
        LilWindEmotes.Place(_front, pose.RightLeg, -.0002f);

        // Fit the copies to the original outfit before turning the whole rig towards the pet.
        void Face(float direction)
        {
            _root.position = new Vector3(bounds.center.x + .1f * direction * scale, bounds.center.y,
                _source.transform.position.z - .0001f);
            _root.localScale = new Vector3(direction * scale / parent.x, scale / parent.y, 1f);
        }

        var original = _source.flipX ? -1f : 1f;
        Face(original);
        var depth = _outfit.Follow(_root, scale, original, tint.a, _near, _far, pose);
        LilWindEmotes.Place(_near, pose.LeftHand, depth);
        LilWindEmotes.Place(_far, pose.RightHand, .002f);
        if (original != _facing)
        {
            Face(_facing);
        }
    }

    public void Dispose()
    {
        foreach (var renderer in _hidden)
        {
            if (renderer)
            {
                renderer.forceRenderingOff = false;
            }
        }

        _hidden.Clear();
        if (_root)
        {
            _root.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(_root.gameObject);
        }
    }

    // Load the back leg, switch feet in a short hop, then reach the pet at 0.25 s.
    internal static EmotePose Sample(float seconds)
    {
        float Ease(float from, float to)
        {
            var t = Math.Clamp((seconds - from) / (to - from), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        var wind = Ease(0f, .14f) - Ease(.15f, .21f);
        var hop = Ease(.14f, .195f) - Ease(.195f, .25f);
        var kick = Ease(.18f, .28f) - Ease(.34f, .54f);
        var reach = Ease(.19f, .25f) - Ease(.27f, .41f);
        var land = Ease(.42f, .54f) - Ease(.54f, .65f);
        var body = new EmotePart(.08f * wind - .11f * kick,
            .09f * wind + .17f * hop + .072f * kick - .04f * land,
            12f * kick - 13f * wind - 4f * land);
        var back = body.Point(-.38f, -.57f);
        var front = body.Point(.38f, -.57f);
        var near = body.Point(-.52f + .5f * wind - .5f * kick, -.29f + .18f * wind + .44f * kick);
        var far = body.Point(.66f - .09f * wind + .27f * kick, -.25f + .29f * wind + .27f * kick);
        var hands = .85f * (Ease(0f, .09f) - Ease(.47f, .62f));
        // Tuck the open end of each leg under the torso as the boot swings out.
        return new EmotePose(body,
            new EmotePart(back.X, back.Y + .1f * wind, -80f * wind, 1f, 1f + .16f * wind - .07f * land),
            new EmotePart(front.X, front.Y + .145f * kick, 90.5f * kick, 1f, 1f + .655f * reach - .07f * land),
            new EmotePart(near.X, near.Y, -30f * wind + 46f * kick, hands, hands),
            new EmotePart(far.X, far.Y, 37f * wind - 20f * kick, hands, hands), RightBehind: true);
    }
}
