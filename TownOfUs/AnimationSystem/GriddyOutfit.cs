using UnityEngine;

namespace TownOfUs.AnimationSystem;

/// <summary>Only the rendered outfit follows the dance. The player's animator and name stay in place.</summary>
internal sealed class GriddyOutfit
{
    private readonly List<(SpriteRenderer Source, SpriteRenderer Copy)> _layers = [];
    private readonly SpriteRenderer _body;

    internal GriddyOutfit(List<Renderer> hidden, SpriteRenderer body, Transform torso)
    {
        _body = body;
        BodyVisible = !body.forceRenderingOff;
        foreach (var renderer in hidden)
        {
            if (renderer == body || renderer.TryCast<SpriteRenderer>() is not { } source)
            {
                continue;
            }

            var layer = new GameObject("GriddyOutfit");
            layer.transform.SetParent(torso, false);
            _layers.Add((source, layer.AddComponent<SpriteRenderer>()));
        }
    }

    internal bool BodyVisible { get; }

    // Sample the rendered disguise, including cosmetics on a meeting portrait.
    internal bool HasVisibleLayers => _layers.Exists(static layer => IsVisible(layer.Source));

    private static bool IsVisible(SpriteRenderer source) =>
        source && source.enabled && source.gameObject.activeInHierarchy && source.sprite && source.color.a > 0f;

    internal float Follow(Transform root, float scale, float facing, float alpha,
        SpriteRenderer nearHand, SpriteRenderer farHand, EmotePose pose)
    {
        var order = _body.sortingOrder;
        var front = -.0005f;
        foreach (var (source, copy) in _layers)
        {
            copy.enabled = alpha > 0f && IsVisible(source);
            if (!copy.enabled)
            {
                continue;
            }

            // Follow the current disguise, animated hats and any changes of colour or opacity.
            copy.gameObject.layer = source.gameObject.layer;
            copy.sprite = source.sprite;
            copy.sharedMaterial = source.sharedMaterial;
            var color = source.color;
            color.a = Mathf.Min(color.a, alpha);
            copy.color = color;
            copy.maskInteraction = source.maskInteraction;
            copy.sortingLayerID = source.sortingLayerID;
            copy.sortingOrder = source.sortingOrder;
            copy.flipX = source.flipX;
            copy.flipY = source.flipY;

            // Convert the unanimated layer to the rig's space. Cancel the rig reflection here:
            // a left-facing hat can have its own artwork, including lettering.
            var original = source.transform;
            var target = copy.transform;
            var size = original.lossyScale;
            var position = root.InverseTransformPoint(original.position);
            position.z = original.position.z > _body.transform.position.z
                ? Mathf.Max(.001f, position.z)
                : Mathf.Min(-.0007f, position.z);
            target.localPosition = position;
            target.localRotation = Quaternion.Euler(0f, 0f, facing * (original.eulerAngles.z - root.eulerAngles.z));
            target.localScale = new Vector3(facing * size.x / scale, size.y / scale, 1f);
            front = Mathf.Min(front, position.z);
            order = Math.Max(order, copy.sortingOrder);
        }

        nearHand.sortingOrder = pose.LeftBehind ? _body.sortingOrder : order;
        farHand.sortingOrder = pose.RightBehind ? _body.sortingOrder : order;
        return front - .0005f;
    }
}
