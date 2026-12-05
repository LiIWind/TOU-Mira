using System.Collections;
using HarmonyLib;
using MiraAPI.Keybinds;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using Rewired;
using UnityEngine;

namespace TownOfUs.Modules;

[RegisterCustomKeybinds]
public static class LilWindEmoteKeybinds
{
    public static MiraKeybind SixSeven { get; } = new("Emote: 67", KeyboardKeyCode.Alpha6);
    public static MiraKeybind Griddy { get; } = new("Emote: Griddy", KeyboardKeyCode.Alpha7);
}

public enum LilWindEmote : byte
{
    SixSeven = 0,
    Griddy = 1,
}

/// <summary>
/// Emotes: the player stops, turns to the camera and plays a short animation that everyone sees.
/// Moving cancels it, like petting a pet. Ghosts can emote too (only other ghosts see it), and in a meeting the emote
/// plays on the player's portrait.
/// </summary>
[HarmonyPatch]
public static class LilWindEmotes
{
    private const string Path = "TownOfUs.Resources.LilWind.Emotes";
    private const float Ppu = 100f;

    // Sprite sizes in world units at Ppu (the front body image is 232x256).
    private const float BodyHeight = 2.56f;
    private static readonly Vector2 HandOffset = new(1.18f, -0.27f);

    private static readonly LoadableAsset<Sprite> FrontBody =
        new LoadableResourceAsset($"{Path}.EmoteFrontBody.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> FrontHighlight =
        new LoadableResourceAsset($"{Path}.EmoteFrontHighlight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> HandLeft =
        new LoadableResourceAsset($"{Path}.EmoteHandLeft.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> HandRight =
        new LoadableResourceAsset($"{Path}.EmoteHandRight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> Torso =
        new LoadableResourceAsset($"{Path}.EmoteTorso.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> LegLeft =
        new LoadableResourceAsset($"{Path}.EmoteLegLeft.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> LegRight =
        new LoadableResourceAsset($"{Path}.EmoteLegRight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> FistLeft =
        new LoadableResourceAsset($"{Path}.EmoteFistLeft.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> FistRight =
        new LoadableResourceAsset($"{Path}.EmoteFistRight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> OkLeft =
        new LoadableResourceAsset($"{Path}.EmoteOkLeft.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> OkRight =
        new LoadableResourceAsset($"{Path}.EmoteOkRight.png", TownOfUsPlugin.TouAssembly, Ppu);

    // Griddy: where the "goggles" hands sit so the finger rings land on the visor.
    private static readonly Vector2 GoggleLeft = new(-0.494f, 0.536f);
    private static readonly Vector2 GoggleRight = new(0.434f, 0.536f);
    private const float GriddyBeat = 0.4f;
    private const float GriddyGoggleTime = 1.8f;

    private static readonly HashSet<byte> Running = [];
    private static readonly HashSet<byte> StopRequested = [];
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
        LilWindEmoteKeybinds.SixSeven.OnActivate(() => TryStart(LilWindEmote.SixSeven));
        LilWindEmoteKeybinds.Griddy.OnActivate(() => TryStart(LilWindEmote.Griddy));
    }

    public static bool IsEmoting(PlayerControl player)
    {
        return player && Running.Contains(player.PlayerId);
    }

    private static void TryStart(LilWindEmote emote)
    {
        var player = PlayerControl.LocalPlayer;
        if (!CanStart(player))
        {
            return;
        }

        RpcEmote(player, (byte)emote);
    }

    private static bool CanStart(PlayerControl? player)
    {
        if (!player || !player!.Data || player.Data.Disconnected || IsEmoting(player) || ExileController.Instance ||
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

        return MeetingHud.Instance || ExileController.Instance || player.inVent || player.walkingToVent ||
               player.onLadder || player.inMovingPlat;
    }

    [MethodRpc((uint)TownOfUsRpc.LilWindEmote)]
    public static void RpcEmote(PlayerControl player, byte emote)
    {
        if (!player || !player.Data || IsEmoting(player) || !Enum.IsDefined(typeof(LilWindEmote), emote))
        {
            return;
        }

        // In a meeting only the living, on their portrait.
        var icon = MeetingHud.Instance ? GetMeetingIcon(player) : null;
        if (MeetingHud.Instance && (player.Data.IsDead || !icon))
        {
            return;
        }

        StopRequested.Remove(player.PlayerId);
        Running.Add(player.PlayerId);
        Coroutines.Start(CoEmote(player, (LilWindEmote)emote, icon));
    }

    [MethodRpc((uint)TownOfUsRpc.LilWindEmoteStop)]
    public static void RpcStopEmote(PlayerControl player)
    {
        if (player && IsEmoting(player))
        {
            StopRequested.Add(player.PlayerId);
        }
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

        var griddy = emote == LilWindEmote.Griddy;
        var body = NewRenderer("Body", root.transform, (griddy ? Torso : FrontBody).LoadAsset(), 0f);
        var highlight = NewRenderer("Highlight", root.transform, FrontHighlight.LoadAsset(), -0.0005f);
        var leftArm = NewRenderer("LeftHand", root.transform, (griddy ? FistLeft : HandLeft).LoadAsset(), -0.001f);
        var rightArm = NewRenderer("RightHand", root.transform, (griddy ? FistRight : HandRight).LoadAsset(), -0.001f);
        var parts = new List<SpriteRenderer> { body, leftArm, rightArm };
        SpriteRenderer? leftLeg = null;
        SpriteRenderer? rightLeg = null;
        if (griddy)
        {
            // The legs go behind the body, so a raised leg slides up under it.
            leftLeg = NewRenderer("LeftLeg", root.transform, LegLeft.LoadAsset(), 0.0005f);
            rightLeg = NewRenderer("RightLeg", root.transform, LegRight.LoadAsset(), 0.0005f);
            parts.Add(leftLeg);
            parts.Add(rightLeg);
        }

        // Same material as the body, so it takes the player's colour (and any change to it, like camouflage).
        foreach (var part in parts)
        {
            part.sharedMaterial = bodySprite.material;
        }

        // Drawn where the body is drawn, and cut by the same mask (the meeting portrait is masked).
        var renderers = parts.Append(highlight).ToArray();
        foreach (var renderer in renderers)
        {
            renderer.sortingLayerID = bodySprite.sortingLayerID;
            renderer.sortingOrder = bodySprite.sortingOrder;
            renderer.maskInteraction = bodySprite.maskInteraction;
        }

        var limbs = new EmoteLimbs(leftArm, rightArm, leftLeg, rightLeg);

        var hidden = new List<Renderer> { bodySprite };
        if (cosmetics.skin && cosmetics.skin.layer)
        {
            hidden.Add(cosmetics.skin.layer);
        }

        if (cosmetics.visor && cosmetics.visor.Image)
        {
            hidden.Add(cosmetics.visor.Image);
        }

        // All clothes go for the emote: the hat too, not only the skin and visor.
        if (cosmetics.hat)
        {
            foreach (var renderer in cosmetics.hat.GetComponentsInChildren<Renderer>(true))
            {
                hidden.Add(renderer);
            }
        }

        var time = 0f;
        var duration = GetDuration(emote);
        var stoppedByMoving = false;

        while (time < duration)
        {
            if (MustStop(player, inMeeting, wasDead, icon) || stoppedByMoving)
            {
                break;
            }

            // The owner decides when moving cancels it; everyone else follows the stop message.
            if (!inMeeting && player.AmOwner && time > 0.15f && player.MyPhysics && player.MyPhysics.body &&
                player.MyPhysics.body.velocity.sqrMagnitude > 0.01f)
            {
                stoppedByMoving = true;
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
            var alpha = bodySprite.enabled ? bodySprite.color.a : 0f;

            // A ghost is seen only by the dead.
            var local = PlayerControl.LocalPlayer;
            if (!inMeeting && wasDead && !player.AmOwner && (!local || !local.Data || !local.Data.IsDead))
            {
                alpha = 0f;
            }

            foreach (var renderer in renderers)
            {
                renderer.gameObject.layer = bodySprite.gameObject.layer;
            }

            root.transform.position = new Vector3(bounds.center.x, bounds.min.y + (BodyHeight * scale / 2f),
                bodySprite.transform.position.z - 0.0001f);
            root.transform.localScale = new Vector3(scale / parent.lossyScale.x, scale / parent.lossyScale.y, 1f);

            Animate(emote, time, duration, root.transform, limbs);

            foreach (var renderer in renderers)
            {
                renderer.color = renderer.color.SetAlpha(alpha);
            }

            time += Time.deltaTime;
            yield return null;
        }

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
    }

    private static float GetDuration(LilWindEmote emote)
    {
        return emote switch
        {
            LilWindEmote.Griddy => 4f,
            _ => 3f,
        };
    }

    private sealed record EmoteLimbs(
        SpriteRenderer Left,
        SpriteRenderer Right,
        SpriteRenderer? LeftLeg,
        SpriteRenderer? RightLeg);

    private static void Animate(LilWindEmote emote, float time, float duration, Transform root, EmoteLimbs limbs)
    {
        var left = limbs.Left.transform;
        var right = limbs.Right.transform;
        switch (emote)
        {
            case LilWindEmote.Griddy:
            {
                // Heel taps on alternating legs, fists pumping, then the finger goggles on the visor.
                var beat = time / GriddyBeat;
                var step = Mathf.FloorToInt(beat);
                var hop = Mathf.Sin((beat - step) * Mathf.PI);
                var leftUp = step % 2 == 0;
                const float legLift = 0.14f;

                if (limbs.LeftLeg && limbs.RightLeg)
                {
                    var leftLift = leftUp ? hop * legLift : 0f;
                    var rightLift = leftUp ? 0f : hop * legLift;
                    limbs.LeftLeg!.transform.localPosition = new Vector3(-leftLift * 0.3f, leftLift, 0.0005f);
                    limbs.RightLeg!.transform.localPosition = new Vector3(rightLift * 0.3f, rightLift, 0.0005f);
                }

                // Hands pop in at the start, swap from fists to goggles, and pop out at the end.
                const float popTime = 0.12f;
                var pop = Mathf.Clamp01(Mathf.Min(time, duration - time) / popTime);
                var swap = Mathf.Clamp01(Mathf.Abs(time - GriddyGoggleTime) / popTime);
                var goggles = time >= GriddyGoggleTime;
                var leftSprite = (goggles ? OkLeft : FistLeft).LoadAsset();
                var rightSprite = (goggles ? OkRight : FistRight).LoadAsset();
                if (limbs.Left.sprite != leftSprite)
                {
                    limbs.Left.sprite = leftSprite;
                }

                if (limbs.Right.sprite != rightSprite)
                {
                    limbs.Right.sprite = rightSprite;
                }

                if (goggles)
                {
                    var shake = hop * 0.03f;
                    left.localPosition = new Vector3(GoggleLeft.x, GoggleLeft.y - shake, -0.001f);
                    right.localPosition = new Vector3(GoggleRight.x, GoggleRight.y - shake, -0.001f);
                    left.localRotation = Quaternion.identity;
                    right.localRotation = Quaternion.identity;
                }
                else
                {
                    // Arms pump in turn with the legs.
                    var swing = Mathf.Sin(beat * Mathf.PI);
                    const float lift = 0.22f;
                    left.localPosition = new Vector3(-HandOffset.x, HandOffset.y - 0.08f + (swing * lift), -0.001f);
                    right.localPosition = new Vector3(HandOffset.x, HandOffset.y - 0.08f - (swing * lift), -0.001f);
                    left.localRotation = Quaternion.Euler(0f, 0f, -swing * 15f);
                    right.localRotation = Quaternion.Euler(0f, 0f, -swing * 15f);
                }

                left.localScale = Vector3.one * (pop * swap);
                right.localScale = Vector3.one * (pop * swap);

                // The body dips on every tap.
                root.localPosition += new Vector3(0f, -hop * 0.035f, 0f);
                break;
            }

            default:
            {
                // Hands pop out, then go up and down in turn, palms up.
                const float popTime = 0.15f;
                var pop = Mathf.Clamp01(Mathf.Min(time, duration - time) / popTime);
                var wave = Mathf.Sin(time * Mathf.PI * 2f * 2.2f);
                const float lift = 0.25f;

                left.localPosition = new Vector3(-HandOffset.x, HandOffset.y + (wave * lift), -0.001f);
                right.localPosition = new Vector3(HandOffset.x, HandOffset.y - (wave * lift), -0.001f);
                left.localRotation = Quaternion.Euler(0f, 0f, wave * 6f);
                right.localRotation = Quaternion.Euler(0f, 0f, wave * 6f);
                left.localScale = Vector3.one * pop;
                right.localScale = Vector3.one * pop;

                // A small bob with the rhythm.
                var bob = Mathf.Abs(wave) * 0.04f;
                root.localPosition += new Vector3(0f, bob, 0f);
                break;
            }
        }
    }

    private static SpriteRenderer NewRenderer(string name, Transform parent, Sprite sprite, float z)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 0f, z);
        go.layer = parent.gameObject.layer;
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        return renderer;
    }
}
