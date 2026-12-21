using PowerTools;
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
        private readonly PlayerAnimationGroup animations;
        private readonly SpriteAnim body;
        private ReplayMotion? motion;
        private bool skinLoaded;
        private Look? current;
        private bool flipped;
        private SpriteRenderer[] sprites = Array.Empty<SpriteRenderer>();
        private float refreshAt;

        public Figure(Transform parent)
        {
            model = Object.Instantiate(HudManager.Instance.IntroPrefab.PlayerPrefab, parent);
            animations = PlayerControl.LocalPlayer.MyPhysics.Animations.group;
            model.SetBodyType(animations.BodyType);
            var sprite = model.cosmetics.currentBodySprite.BodySprite;
            body = sprite.GetComponent<SpriteAnim>();
            if (!body)
            {
                if (!sprite.GetComponent<Animator>()) sprite.gameObject.AddComponent<Animator>();
                body = sprite.gameObject.AddComponent<SpriteAnim>();
            }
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
            motion = null;
        }

        private void Animate(ReplayMotion next, bool changed)
        {
            if (motion != next)
            {
                var clip = next switch
                {
                    ReplayMotion.Run => animations.RunAnim,
                    ReplayMotion.ClimbUp => animations.ClimbUpAnim,
                    ReplayMotion.ClimbDown => animations.ClimbDownAnim,
                    _ => animations.IdleAnim
                };
                if (clip) body.Play(clip);
            }

            var cosmetics = model.cosmetics;
            var loaded = cosmetics.HasSkinLoaded();
            if (motion != next || changed || (loaded && !skinLoaded))
            {
                switch (next)
                {
                    case ReplayMotion.Run: cosmetics.AnimateSkinRun(); break;
                    case ReplayMotion.ClimbUp: cosmetics.AnimateClimb(false); break;
                    case ReplayMotion.ClimbDown: cosmetics.AnimateClimb(true); break;
                    default: cosmetics.AnimateSkinIdle(); break;
                }
            }
            skinLoaded = loaded;
            motion = next;
        }

        private void MatchBody(Pose pose, Look look)
        {
            // Match the sprite's world scale and pivot, including any scale inherited from the ship.
            var rootTransform = model.transform;
            var actual = body.transform.lossyScale;
            if (Mathf.Abs(actual.x) > .0001f && Mathf.Abs(actual.y) > .0001f)
            {
                var scale = rootTransform.localScale;
                scale.x *= Mathf.Abs(look.ScaleX / actual.x);
                scale.y *= Mathf.Abs(look.ScaleY / actual.y);
                rootTransform.localScale = scale;
            }
            var offset = body.transform.position - rootTransform.position;
            rootTransform.position = Position(pose.X, pose.Y) +
                new Vector3(pose.BodyOffsetX - offset.x, pose.BodyOffsetY - offset.y);
        }

        public void Show(Pose pose)
        {
            var look = pose.Appearance!;
            var alpha = look.Alpha * .45f;
            // Alpha and size can change every frame. Reapplying the skin would restart its animation.
            var changed = current == null || current.ColorId != look.ColorId || current.HatId != look.HatId ||
                current.SkinId != look.SkinId || current.VisorId != look.VisorId ||
                current.Camouflaged != look.Camouflaged;
            if (changed)
            {
                model.gameObject.SetActive(true);
                model.RawSetAppearance(new VisualAppearance(TownOfUsAppearances.Default)
                {
                    ColorId = look.ColorId, HatId = look.HatId, SkinId = look.SkinId, VisorId = look.VisorId,
                    PlayerName = "", NameVisible = false, PetId = "pet_EmptyPet",
                    Size = Vector3.one,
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
            Animate(pose.Motion, changed);
            MatchBody(pose, look);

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
            var sprite = LilWindAssets.ChronologistKillFlash.LoadAsset();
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
