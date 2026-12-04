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
}

public enum LilWindEmote : byte
{
    SixSeven = 0,
}

/// <summary>
/// Emotes: the player stops, turns to the camera and plays a short animation that everyone sees.
/// Moving cancels it, like petting a pet.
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
        return player && player!.Data && !player.Data.IsDead && !player.Data.Disconnected && player.CanMove &&
               !MeetingHud.Instance && !ExileController.Instance && !Minigame.Instance &&
               !player.inVent && !player.walkingToVent && !player.onLadder && !player.inMovingPlat &&
               !IsEmoting(player);
    }

    private static bool MustStop(PlayerControl player)
    {
        return !player || !player.Data || player.Data.IsDead || player.Data.Disconnected || MeetingHud.Instance ||
               ExileController.Instance || player.inVent || player.walkingToVent || player.onLadder ||
               player.inMovingPlat || StopRequested.Contains(player.PlayerId);
    }

    [MethodRpc((uint)TownOfUsRpc.LilWindEmote)]
    public static void RpcEmote(PlayerControl player, byte emote)
    {
        if (!player || !player.Data || player.Data.IsDead || IsEmoting(player) ||
            !Enum.IsDefined(typeof(LilWindEmote), emote))
        {
            return;
        }

        StopRequested.Remove(player.PlayerId);
        Running.Add(player.PlayerId);
        Coroutines.Start(CoEmote(player, (LilWindEmote)emote));
    }

    [MethodRpc((uint)TownOfUsRpc.LilWindEmoteStop)]
    public static void RpcStopEmote(PlayerControl player)
    {
        if (player && IsEmoting(player))
        {
            StopRequested.Add(player.PlayerId);
        }
    }

    private static IEnumerator CoEmote(PlayerControl player, LilWindEmote emote)
    {
        var playerId = player.PlayerId;
        var cosmetics = player.cosmetics;
        var bodySprite = cosmetics.currentBodySprite.BodySprite;

        var root = new GameObject("LilWindEmote");
        root.transform.SetParent(player.transform, false);
        root.layer = bodySprite.gameObject.layer;

        var body = NewRenderer("Body", root.transform, FrontBody.LoadAsset(), 0f);
        var highlight = NewRenderer("Highlight", root.transform, FrontHighlight.LoadAsset(), -0.0005f);
        var leftArm = NewRenderer("LeftHand", root.transform, HandLeft.LoadAsset(), -0.001f);
        var rightArm = NewRenderer("RightHand", root.transform, HandRight.LoadAsset(), -0.001f);

        // Same material as the body, so it takes the player's colour (and any change to it, like camouflage).
        body.sharedMaterial = bodySprite.material;
        leftArm.sharedMaterial = bodySprite.material;
        rightArm.sharedMaterial = bodySprite.material;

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
            if (MustStop(player) || stoppedByMoving)
            {
                break;
            }

            // The owner decides when moving cancels it; everyone else follows the stop message.
            if (player.AmOwner && time > 0.15f && player.MyPhysics && player.MyPhysics.body &&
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
            root.transform.position = new Vector3(bounds.center.x, bounds.min.y + (BodyHeight * scale / 2f),
                bodySprite.transform.position.z - 0.0001f);
            root.transform.localScale = new Vector3(scale / player.transform.lossyScale.x,
                scale / player.transform.lossyScale.y, 1f);

            Animate(emote, time, duration, root.transform, leftArm.transform, rightArm.transform);

            foreach (var renderer in new[] { body, highlight, leftArm, rightArm })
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
            _ => 3f,
        };
    }

    private static void Animate(LilWindEmote emote, float time, float duration, Transform root, Transform left,
        Transform right)
    {
        switch (emote)
        {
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
