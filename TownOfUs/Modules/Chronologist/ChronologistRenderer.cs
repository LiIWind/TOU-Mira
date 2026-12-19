using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Utilities.Appearances;
using UnityEngine;
using Pose = TownOfUs.Modules.LilWindRoles.Pose;
using Object = UnityEngine.Object;

namespace TownOfUs.Modules.Chronologist;

internal sealed class ChronologistRenderer : IDisposable
{
    private static GameObject? flashes;
    private static readonly int Layer = LayerMask.NameToLayer("Players");
    private readonly Dictionary<byte, Figure> figures = new();
    private readonly GameObject root = new("ChronologistReplay");

    public ChronologistRenderer()
    {
        try { root.transform.SetParent(ShipStatus.Instance.transform, false); }
        catch
        {
            Dispose();
            throw;
        }
    }

    private sealed class Figure
    {
        private readonly PoolablePlayer model;
        private Look? current;
        private bool flipped;
        private SpriteRenderer[] sprites = Array.Empty<SpriteRenderer>();
        private float refreshAt;

        public Figure(Transform parent)
        {
            model = Object.Instantiate(HudManager.Instance.IntroPrefab.PlayerPrefab, parent);
            model.gameObject.SetActive(false);
            model.cosmetics.SetMaskType(PlayerMaterial.MaskType.None);
            model.cosmetics.nameText.gameObject.SetActive(false);
            model.cosmetics.colorBlindText.gameObject.SetActive(false);
            if (model.cosmetics.currentPet) model.cosmetics.currentPet.gameObject.SetActive(false);
            foreach (var collider in model.GetComponentsInChildren<Collider2D>(true)) collider.enabled = false;
            foreach (var button in model.GetComponentsInChildren<PassiveButton>(true)) button.enabled = false;
        }

        public void Hide()
        {
            if (current == null) return;
            model.gameObject.SetActive(false);
            current = null;
        }

        public void Show(Pose pose)
        {
            var look = pose.Appearance!;
            var alpha = look.Alpha * .45f;
            var changed = current != look;
            model.transform.position = Position(pose.X, pose.Y);
            if (changed)
            {
                model.gameObject.SetActive(true);
                model.RawSetAppearance(new VisualAppearance(TownOfUsAppearances.Default)
                {
                    ColorId = look.ColorId, HatId = look.HatId, SkinId = look.SkinId, VisorId = look.VisorId,
                    PlayerName = "", NameVisible = false, PetId = "pet_EmptyPet",
                    Size = new Vector3(look.ScaleX, look.ScaleY, 1),
                    RendererColor = new Color(1, 1, 1, alpha),
                    PlayerMaterialColor = look.Camouflaged ? Color.grey : null
                });
                current = look;
            }
            if (changed || flipped != pose.FlipX)
            {
                flipped = pose.FlipX;
                model.SetFlipX(flipped);
            }

            // Cosmetics may finish loading after the outfit has been assigned.
            if (changed || Time.time >= refreshAt)
            {
                foreach (var child in model.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = Layer;
                sprites = model.GetComponentsInChildren<SpriteRenderer>(true).ToArray();
                refreshAt = Time.time + .25f;
            }
            foreach (var sprite in sprites)
            {
                if (!sprite) continue;
                var color = sprite.color;
                color.a = alpha;
                sprite.color = color;
            }
        }
    }

    private static Vector3 Position(float x, float y) => new(x, y, y / 1000f - .001f);

    public void Draw(ReplayClip clip, float time)
    {
        foreach (var id in clip.Ids)
        {
            figures.TryGetValue(id, out var figure);
            if (!clip.TryPoseAt(id, time, out var pose))
            {
                figure?.Hide();
                continue;
            }
            if (figure == null) figures[id] = figure = new Figure(root.transform);
            figure.Show(pose);
        }
        FlashDeaths(clip, time);
    }

    public static void FlashDeaths(ReplayClip clip, float time)
    {
        while (clip.TryNextDeath(time, out var mark))
        {
            if (!flashes)
            {
                flashes = new GameObject("ChronologistFlashes");
                flashes.transform.SetParent(ShipStatus.Instance.transform, false);
            }
            var sprite = TouAssets.KillSprite.LoadAsset();
            Flash(sprite, mark.X, mark.Y, .85f, .18f, Color.red);
            Flash(sprite, mark.X, mark.Y, .5f, .5f, Color.white);
            if (mark.Attacker is not { } attacker || !clip.Contains(attacker.X, attacker.Y)) continue;
            float dx = attacker.X - mark.X, dy = attacker.Y - mark.Y;
            if (dx * dx + dy * dy <= 2.25f)
                Flash(sprite, mark.X + dx / 2, mark.Y + dy / 2, .3f, .2f, Color.red);
        }
    }

    private static void Flash(Sprite sprite, float x, float y, float size, float lifetime, Color tint)
    {
        var obj = new GameObject("KillFlash") { layer = Layer };
        Object.Destroy(obj, lifetime);
        obj.transform.SetParent(flashes!.transform, false);
        obj.transform.position = Position(x, y) - Vector3.forward * .002f;
        obj.transform.localScale = Vector3.one * (size / sprite.bounds.size.x);
        var image = obj.AddComponent<SpriteRenderer>();
        image.sprite = sprite;
        image.color = tint;
        image.sortingOrder = 2;
    }

    public static void ClearFlashes()
    {
        if (flashes) Object.Destroy(flashes);
        flashes = null;
    }

    public void Dispose()
    {
        if (root) Object.Destroy(root);
        figures.Clear();
    }
}
