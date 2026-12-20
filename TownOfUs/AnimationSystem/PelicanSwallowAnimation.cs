using System.Collections;
using MiraAPI.Utilities;
using Reactor.Utilities;
using TownOfUs.Modules;
using TownOfUs.Roles.Neutral;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfUs.AnimationSystem;

/// <summary>A local emote for the two participants. Neither player transform drives the other.</summary>
internal static class PelicanSwallowAnimation
{
    private const int Segments = 24;
    private static readonly HashSet<byte> Actors = [];
    private static readonly LoadableResourceAsset LowerBody = Art("LowerBody");
    private static readonly LoadableResourceAsset Chin = Art("Chin");
    private static readonly LoadableResourceAsset[] Bites = Enumerable.Range(0, PelicanSwallowPose.FrameCount)
        .Select(i => Art($"Bite{i}")).ToArray();

    private static LoadableResourceAsset Art(string name) =>
        new($"TownOfUs.Resources.LilWind.Pelican.{name}.png", TownOfUsPlugin.TouAssembly, 100f);

    internal static bool IsPlaying(PlayerControl player) => Actors.Contains(player.PlayerId);

    private static bool Visible(SpriteRenderer body) =>
        body && body.enabled && body.gameObject.activeInHierarchy && body.color.a >= .99f;

    internal static void Play(PlayerControl? pelican, PlayerControl victim)
    {
        if (!pelican || (!pelican!.AmOwner && !victim.AmOwner) || MeetingHud.Instance || ExileController.Instance)
        {
            return;
        }

        // A missing cosmetic or asset must never interrupt the real swallow.
        try
        {
            if (!LocalSettingsTabSingleton<TouLocalTabGameplay>.Instance.PelicanSwallowAnimation.Value ||
                IsPlaying(pelican) || IsPlaying(victim))
            {
                return;
            }

            var body = pelican.cosmetics.currentBodySprite.BodySprite;
            var target = victim.cosmetics.currentBodySprite.BodySprite;
            var bounds = target.bounds;
            if (!Visible(body) || !Visible(target) || body.bounds.size.y <= 0f || bounds.size.y <= 0f)
            {
                return;
            }

            Coroutines.Start(Animate(pelican, victim, body, target.material, bounds));
        }
        catch (Exception e)
        {
            Warning($"Could not play Pelican swallow: {e}");
        }
    }

    private static IEnumerator Animate(PlayerControl pelican, PlayerControl victim, SpriteRenderer body,
        Material targetMaterial, Bounds target)
    {
        var pelicanId = pelican.PlayerId;
        var victimId = victim.PlayerId;
        var height = body.bounds.size.y;
        var hidden = LilWindEmotes.OutfitRenderers(pelican.cosmetics);
        hidden.RemoveAll(r => !r || (r.forceRenderingOff && !LilWindEmotes.IsEmoting(pelican)));
        var root = new GameObject("PelicanSwallow");
        Actors.Add(pelicanId);
        Actors.Add(victimId);
        try
        {
            Transform Child(string name, Transform parent)
            {
                var child = new GameObject(name) { layer = body.gameObject.layer };
                child.transform.SetParent(parent, false);
                return child.transform;
            }

            void Sort(Renderer r, int order)
            {
                r.sortingLayerID = body.sortingLayerID;
                r.sortingOrder = body.sortingOrder + order;
            }

            SpriteRenderer Part(Transform parent, Sprite sprite, int order, Material? material = null)
            {
                var r = Child(sprite.name, parent).gameObject.AddComponent<SpriteRenderer>();
                r.sprite = sprite;
                if (material)
                {
                    r.sharedMaterial = material;
                }

                Sort(r, order);
                return r;
            }

            var suit = body.material;
            var feet = Part(root.transform, LowerBody.LoadAsset(), 2, suit);
            feet.transform.localScale = Vector3.one * (height / LilWindEmotes.BodyHeight);
            var head = Child("Head", root.transform);
            Part(head, LilWindEmotes.Torso.LoadAsset(), 7, suit);
            Part(head, Chin.LoadAsset(), 8, suit);
            var shine = Part(head, LilWindEmotes.FrontHighlight.LoadAsset(), 9);
            var frames = Bites.Select(b => b.LoadAsset()).ToArray();
            var mouth = Part(head, frames[0], 10);

            // The real victim is already off-map. Only this front-facing emote copy moves.
            var prey = Child("Victim", root.transform);
            Part(prey, LilWindEmotes.FrontBody.LoadAsset(), 5, targetMaterial);
            Part(prey, shine.sprite, 6);

            LineRenderer Stroke(string name, int order, Color color, float width)
            {
                var line = Child(name, root.transform).gameObject.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.sharedMaterial = shine.sharedMaterial;
                line.startColor = line.endColor = color;
                line.startWidth = line.endWidth = width * height;
                line.numCapVertices = 8;
                line.numCornerVertices = 4;
                line.positionCount = Segments + 1;
                Sort(line, order);
                return line;
            }

            var outline = Stroke("Outline", 1, Color.black, .56f);
            var shadow = Stroke("Shadow", 3, suit.GetColor(ShaderID.BackColor), .495f);
            var fill = Stroke("Suit", 4, suit.GetColor(ShaderID.BodyColor), .405f);
            fill.transform.localPosition = Vector3.up * (.035f * height);

            for (var t = 0f; t < 1f; t += Time.deltaTime / PelicanSwallowPose.Duration)
            {
                if (!root || !Visible(body) || pelican.HasDied() || victim.HasDied() || MeetingHud.Instance ||
                    ExileController.Instance || pelican.inVent || pelican.onLadder || pelican.inMovingPlat ||
                    (t > 0f && !PelicanRole.IsSwallowed(victim)))
                {
                    break;
                }

                var origin = body.bounds.center;
                var delta = (target.center - origin) / height;
                // Abort on a teleport, including a holding-spot snap arriving before this effect.
                if (delta.sqrMagnitude > 100f)
                {
                    break;
                }

                foreach (var renderer in hidden)
                {
                    if (renderer)
                    {
                        renderer.forceRenderingOff = true;
                    }
                }

                var pose = new PelicanSwallowPose(t, delta.x, -delta.y, target.size.y / height);
                root.transform.position = origin;
                var (tipX, tipY) = pose.Spine(1f);
                // The front-facing torso sprite is centred below the visor.
                head.localRotation = Quaternion.Euler(0f, 0f, -pose.Face * pose.Turn * Mathf.Rad2Deg);
                head.localPosition = (new Vector3(pose.Face * tipX, -tipY, 0f) +
                                      head.localRotation * Vector3.down * .18f) * height;
                head.localScale = new Vector3(1f + .13f * pose.Open + .16f * pose.Gulp, 1f - .11f * pose.Gulp, 1f)
                                  * (height / LilWindEmotes.BodyHeight);
                mouth.enabled = pose.Open > 0f;
                if (mouth.enabled)
                {
                    mouth.sprite = frames[Mathf.RoundToInt(pose.Open * (frames.Length - 1))];
                }

                prey.gameObject.SetActive(pose.Eaten < 1f);
                prey.localPosition = new Vector3(pose.Face * pose.X, -pose.Y, 0f) * height;
                prey.localScale = Vector3.one * (height / LilWindEmotes.BodyHeight * pose.Scale);
                prey.localRotation = Quaternion.Euler(0f, 0f, pose.Face * 26f * pose.Eaten);
                for (var i = 0; i <= Segments; i++)
                {
                    var (x, y) = pose.Spine((float)i / Segments);
                    var point = new Vector3(pose.Face * x, -y, 0f) * height;
                    outline.SetPosition(i, point);
                    shadow.SetPosition(i, point);
                    fill.SetPosition(i, point);
                }

                yield return null;
            }
        }
        finally
        {
            Actors.Remove(pelicanId);
            Actors.Remove(victimId);
            foreach (var renderer in hidden)
            {
                if (renderer)
                {
                    renderer.forceRenderingOff = false;
                }
            }

            if (root)
            {
                Object.Destroy(root);
            }
        }
    }
}
