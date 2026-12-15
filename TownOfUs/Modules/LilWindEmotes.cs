using System.Collections;
using HarmonyLib;
using MiraAPI.Keybinds;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using Rewired;
using TownOfUs.AnimationSystem;
using TownOfUs.Modules.ControlSystem;
using UnityEngine;

namespace TownOfUs.Modules;

[RegisterCustomKeybinds]
public static class LilWindEmoteKeybinds
{
    public static MiraKeybind SixSeven { get; } = new("Emote: 67", KeyboardKeyCode.Alpha6);
    public static MiraKeybind Griddy { get; } = new("Emote: Griddy", KeyboardKeyCode.Alpha7);
    public static MiraKeybind TakeTheL { get; } = new("Emote: Take the L", KeyboardKeyCode.Alpha8);
    public static MiraKeybind Neymar { get; } = new("Emote: Neymar", KeyboardKeyCode.Alpha9);
    public static MiraKeybind Dab { get; } = new("Emote: Dab", KeyboardKeyCode.Alpha0);

    /// <summary>Hold to open the emote wheel, release over an emote to play it.</summary>
    public static MiraKeybind Wheel { get; } = new("Emote wheel", KeyboardKeyCode.B);
}

public enum LilWindEmote : byte
{
    SixSeven = 0,
    Griddy = 1,
    TakeTheL = 2,
    Neymar = 3,
    Dab = 4,
}

/// <summary>
/// Emotes: the player stops, turns to the camera and plays an animation that everyone sees, until it is stopped.
/// Moving cancels it, like petting a pet; choosing the same emote again stops it, and another emote switches to it. Ghosts can emote too (only other ghosts see it), and in a meeting the emote
/// plays on the player's portrait.
/// </summary>
[HarmonyPatch]
public static class LilWindEmotes
{
    private const string Path = "TownOfUs.Resources.LilWind.Emotes";
    private const float Ppu = 100f;

    // Sprite sizes in world units at Ppu (the front body image is 232x256).
    internal const float BodyHeight = 2.56f;
    private static readonly Vector2 HandOffset = new(1.18f, -0.27f);

    internal static readonly LoadableAsset<Sprite> FrontBody =
        new LoadableResourceAsset($"{Path}.EmoteFrontBody.png", TownOfUsPlugin.TouAssembly, Ppu);

    internal static readonly LoadableAsset<Sprite> FrontHighlight =
        new LoadableResourceAsset($"{Path}.EmoteFrontHighlight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> HandLeft =
        new LoadableResourceAsset($"{Path}.EmoteHandLeft.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> HandRight =
        new LoadableResourceAsset($"{Path}.EmoteHandRight.png", TownOfUsPlugin.TouAssembly, Ppu);

    internal static readonly LoadableAsset<Sprite> Torso =
        new LoadableResourceAsset($"{Path}.EmoteTorso.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> LegLeft =
        new LoadableResourceAsset($"{Path}.EmoteLegLeft.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> LegRight =
        new LoadableResourceAsset($"{Path}.EmoteLegRight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> ThumbFistLeft =
        new LoadableResourceAsset($"{Path}.EmoteThumbFistLeft.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> ThumbFistRight =
        new LoadableResourceAsset($"{Path}.EmoteThumbFistRight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> OkLeft =
        new LoadableResourceAsset($"{Path}.EmoteOkLeft.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> OkRight =
        new LoadableResourceAsset($"{Path}.EmoteOkRight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> LHand =
        new LoadableResourceAsset($"{Path}.EmoteLHandLeft.png", TownOfUsPlugin.TouAssembly, Ppu);

    // Neymar: thumbs in the ears with the fingers spread (A) and wiggling (B), and the tongue out.
    private static readonly LoadableAsset<Sprite> TauntHandA =
        new LoadableResourceAsset($"{Path}.EmoteTauntHandA.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> TauntHandB =
        new LoadableResourceAsset($"{Path}.EmoteTauntHandB.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> Tongue =
        new LoadableResourceAsset($"{Path}.EmoteTongue.png", TownOfUsPlugin.TouAssembly, Ppu);

    // Where the thumb tips sit on the sides of the head (the hands turn around them), where the thumb tip is in the
    // hand image, and where the tongue hangs under the visor.
    private static readonly Vector2 EarLeft = new(-0.55f, 0.48f);
    private static readonly Vector2 EarRight = new(0.49f, 0.48f);
    private static readonly Vector2 ThumbTip = new(0.6f, -0.16f);
    private static readonly Vector2 TonguePosition = new(-0.03f, -0.215f);
    private const float WiggleFrame = 0.2f;

    // Dab: the whole pose in one picture (in the player's colours) and the visor shine over it.
    private static readonly LoadableAsset<Sprite> DabBody =
        new LoadableResourceAsset($"{Path}.EmoteDabBody.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> DabShine =
        new LoadableResourceAsset($"{Path}.EmoteDabShine.png", TownOfUsPlugin.TouAssembly, Ppu);

    // How long each dab is held before switching sides, and how long the snap from standing takes.
    private const float DabHold = 1.2f;
    private const float DabSnap = 0.1f;

    // Legs that reach up under the body, so a leg turned out to the side stays joined to it.
    private static readonly LoadableAsset<Sprite> KickLegLeft =
        new LoadableResourceAsset($"{Path}.EmoteKickLegLeft.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> KickLegRight =
        new LoadableResourceAsset($"{Path}.EmoteKickLegRight.png", TownOfUsPlugin.TouAssembly, Ppu);

    // Take the L: where the "L" hand sits, so the thumb lies along the top of the visor, and how fast the legs kick.
    private static readonly Vector2 LHandPosition = new(-0.62f, 0.76f);
    private const float LHandScale = 0.85f;
    private const float TakeTheLBeat = 0.42f;

    // Where the legs join the body; a kicking leg turns around it.
    private static readonly Vector2 HipLeft = new(-0.38f, -0.64f);
    private static readonly Vector2 HipRight = new(0.36f, -0.64f);

    // Griddy: where the "goggles" hands sit so the finger rings land on the visor.
    private static readonly Vector2 GoggleLeft = new(-0.494f, 0.536f);
    private static readonly Vector2 GoggleRight = new(0.434f, 0.536f);
    private const float GriddyBeat = 0.5f;

    // One trip of the hands: down, up to the visor, and down again.
    private const float GriddyHandCycle = 1f;

    /// <summary>The emotes in the order of the wheel, clockwise from the top.</summary>
    public static readonly LilWindEmote[] All =
        [LilWindEmote.SixSeven, LilWindEmote.Griddy, LilWindEmote.TakeTheL, LilWindEmote.Neymar, LilWindEmote.Dab];

    private static readonly LoadableAsset<Sprite> IconHighlight =
        new LoadableResourceAsset($"{Path}.EmoteIconHighlight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconSixSeven =
        new LoadableResourceAsset($"{Path}.EmoteIconSixSevenBase.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconGriddy =
        new LoadableResourceAsset($"{Path}.EmoteIconGriddyBase.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconGriddyFront =
        new LoadableResourceAsset($"{Path}.EmoteIconGriddyFront.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconTakeTheL =
        new LoadableResourceAsset($"{Path}.EmoteIconTakeLBase.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconTakeTheLHighlight =
        new LoadableResourceAsset($"{Path}.EmoteIconTakeLHighlight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconNeymar =
        new LoadableResourceAsset($"{Path}.EmoteIconTauntBase.png", TownOfUsPlugin.TouAssembly, Ppu);

    // The tongue, in its own colours, drawn over the icon.
    private static readonly LoadableAsset<Sprite> IconNeymarTongue =
        new LoadableResourceAsset($"{Path}.EmoteIconTauntHighlight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconDab =
        new LoadableResourceAsset($"{Path}.EmoteIconDabBase.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly LoadableAsset<Sprite> IconDabHighlight =
        new LoadableResourceAsset($"{Path}.EmoteIconDabHighlight.png", TownOfUsPlugin.TouAssembly, Ppu);

    private static readonly HashSet<byte> Running = [];
    private static readonly HashSet<byte> StopRequested = [];
    private static readonly Dictionary<byte, LilWindEmote> Current = [];
    private static readonly Dictionary<byte, LilWindEmote> Pending = [];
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
        LilWindEmoteKeybinds.TakeTheL.OnActivate(() => TryStart(LilWindEmote.TakeTheL));
        LilWindEmoteKeybinds.Neymar.OnActivate(() => TryStart(LilWindEmote.Neymar));
        LilWindEmoteKeybinds.Dab.OnActivate(() => TryStart(LilWindEmote.Dab));
    }

    public static bool IsEmoting(PlayerControl player)
    {
        return player && Running.Contains(player.PlayerId);
    }

    public static LilWindEmote? GetCurrent(PlayerControl player)
    {
        return player && Current.TryGetValue(player.PlayerId, out var emote) ? emote : null;
    }

    public static string GetName(LilWindEmote emote) => emote switch
    {
        LilWindEmote.SixSeven => "67",
        LilWindEmote.Griddy => "Griddy",
        LilWindEmote.TakeTheL => "Take the L",
        LilWindEmote.Neymar => "Neymar",
        LilWindEmote.Dab => "Dab",
        _ => emote.ToString(),
    };

    /// <summary>
    /// The picture of the emote for the wheel: the part drawn in the player's colours, the visor shine over it,
    /// and an optional part in the player's colours in front of the shine.
    /// </summary>
    public static (Sprite Back, Sprite Shine, Sprite? Front) GetIcon(LilWindEmote emote) => emote switch
    {
        LilWindEmote.Griddy => (IconGriddy.LoadAsset(), IconHighlight.LoadAsset(), IconGriddyFront.LoadAsset()),
        LilWindEmote.TakeTheL => (IconTakeTheL.LoadAsset(), IconTakeTheLHighlight.LoadAsset(), null),
        LilWindEmote.Neymar => (IconNeymar.LoadAsset(), IconNeymarTongue.LoadAsset(), null),
        LilWindEmote.Dab => (IconDab.LoadAsset(), IconDabHighlight.LoadAsset(), null),
        _ => (IconSixSeven.LoadAsset(), IconHighlight.LoadAsset(), null),
    };

    /// <summary>
    /// Who the local player's emotes go to: themselves, or the player they are controlling as the Puppeteer.
    /// </summary>
    public static PlayerControl? GetEmoteTarget()
    {
        var local = PlayerControl.LocalPlayer;
        if (local && PuppeteerControlState.TryGetControlledBy(local.PlayerId, out var controlledId))
        {
            var controlled = GameData.Instance ? GameData.Instance.GetPlayerById(controlledId)?.Object : null;
            if (controlled)
            {
                return controlled;
            }
        }

        return local;
    }

    /// <summary>Whether the local player can emote now, on themselves or on the player they control.</summary>
    public static bool CanEmoteNow()
    {
        var target = GetEmoteTarget();
        return target == PlayerControl.LocalPlayer ? CanStart(target) : CanPuppetStart(target);
    }

    /// <summary>Plays the emote, or stops it when it is already playing, or switches to it from another one.</summary>
    public static void TryStart(LilWindEmote emote)
    {
        var local = PlayerControl.LocalPlayer;
        var target = GetEmoteTarget();
        if (target && target != local)
        {
            if (CanPuppetStart(target))
            {
                RpcPuppetEmote(local, target!.PlayerId, (byte)emote);
            }

            return;
        }

        if (!CanStart(local))
        {
            return;
        }

        RpcEmote(local, (byte)emote);
    }

    // The controlled player cannot move by themselves, so only the place they are in matters.
    private static bool CanPuppetStart(PlayerControl? target)
    {
        return target && target!.Data && !target.Data.Disconnected && !target.Data.IsDead && !MeetingHud.Instance &&
               !ExileController.Instance && !target.inVent && !target.walkingToVent && !target.onLadder &&
               !target.inMovingPlat && !(HudManager.InstanceExists && HudManager.Instance.Chat &&
                                         HudManager.Instance.Chat.IsOpenOrOpening);
    }

    /// <summary>The Puppeteer makes the player they control play an emote.</summary>
    [MethodRpc((uint)TownOfUsRpc.LilWindPuppetEmote)]
    public static void RpcPuppetEmote(PlayerControl puppeteer, byte controlledId, byte emote)
    {
        if (!puppeteer || !PuppeteerControlState.IsControlled(controlledId, out var controllerId) ||
            controllerId != puppeteer.PlayerId)
        {
            return;
        }

        var controlled = GameData.Instance ? GameData.Instance.GetPlayerById(controlledId)?.Object : null;
        if (controlled)
        {
            HandleEmote(controlled!, emote);
        }
    }

    public static bool CanStart(PlayerControl? player)
    {
        if (!player || !player!.Data || player.Data.Disconnected || ExileController.Instance ||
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

        return PelicanSwallowAnimation.IsPlaying(player) || MeetingHud.Instance || ExileController.Instance ||
               player.inVent || player.walkingToVent ||
               player.onLadder || player.inMovingPlat;
    }

    [MethodRpc((uint)TownOfUsRpc.LilWindEmote)]
    public static void RpcEmote(PlayerControl player, byte emote)
    {
        HandleEmote(player, emote);
    }

    private static void HandleEmote(PlayerControl player, byte emote)
    {
        if (!player || !player.Data || !Enum.IsDefined(typeof(LilWindEmote), emote))
        {
            return;
        }

        var chosen = (LilWindEmote)emote;
        if (IsEmoting(player))
        {
            // The same emote again stops it; another one takes over once this one has ended.
            if (Current.TryGetValue(player.PlayerId, out var playing) && playing == chosen)
            {
                Pending.Remove(player.PlayerId);
            }
            else
            {
                Pending[player.PlayerId] = chosen;
            }

            StopRequested.Add(player.PlayerId);
            return;
        }

        Begin(player, chosen);
    }

    private static void Begin(PlayerControl player, LilWindEmote emote)
    {
        // In a meeting only the living, on their portrait.
        var icon = MeetingHud.Instance ? GetMeetingIcon(player) : null;
        if (MeetingHud.Instance && (player.Data.IsDead || !icon))
        {
            return;
        }

        StopRequested.Remove(player.PlayerId);
        Running.Add(player.PlayerId);
        Current[player.PlayerId] = emote;
        Coroutines.Start(CoEmote(player, emote, icon));
    }

    [MethodRpc((uint)TownOfUsRpc.LilWindEmoteStop)]
    public static void RpcStopEmote(PlayerControl player)
    {
        if (player && IsEmoting(player))
        {
            StopRequested.Add(player.PlayerId);
        }
    }

    internal static List<Renderer> OutfitRenderers(CosmeticsLayer cosmetics)
    {
        var renderers = new List<Renderer> { cosmetics.currentBodySprite.BodySprite };
        if (cosmetics.skin && cosmetics.skin.layer)
        {
            renderers.Add(cosmetics.skin.layer);
        }

        if (cosmetics.visor && cosmetics.visor.Image)
        {
            renderers.Add(cosmetics.visor.Image);
        }

        if (cosmetics.hat)
        {
            foreach (var renderer in cosmetics.hat.GetComponentsInChildren<Renderer>(true))
            {
                renderers.Add(renderer);
            }
        }

        return renderers;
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
        var takeTheL = emote == LilWindEmote.TakeTheL;
        var neymar = emote == LilWindEmote.Neymar;
        var dab = emote == LilWindEmote.Dab;
        var withLegs = griddy || takeTheL;
        var body = NewRenderer("Body", root.transform, (withLegs ? Torso : FrontBody).LoadAsset(), 0f);
        var highlight = NewRenderer("Highlight", root.transform, FrontHighlight.LoadAsset(), -0.0005f);
        var leftArm = NewRenderer("LeftHand", root.transform,
            (griddy ? ThumbFistLeft : takeTheL ? LHand : neymar ? TauntHandA : HandLeft).LoadAsset(), -0.001f);
        var rightArm = NewRenderer("RightHand", root.transform,
            (griddy ? ThumbFistRight : neymar ? TauntHandA : HandRight).LoadAsset(), -0.001f);
        var parts = new List<SpriteRenderer> { body, leftArm, rightArm };
        SpriteRenderer? leftLeg = null;
        SpriteRenderer? rightLeg = null;
        SpriteRenderer? leftGoggle = null;
        SpriteRenderer? rightGoggle = null;
        if (griddy)
        {
            // The goggles hands fade in over the fists while the hands travel up.
            leftGoggle = NewRenderer("LeftGoggle", root.transform, OkLeft.LoadAsset(), -0.0011f);
            rightGoggle = NewRenderer("RightGoggle", root.transform, OkRight.LoadAsset(), -0.0011f);
            parts.Add(leftGoggle);
            parts.Add(rightGoggle);
        }

        if (withLegs)
        {
            // The legs go behind the body, so a raised leg slides up under it.
            leftLeg = NewRenderer("LeftLeg", root.transform, (takeTheL ? KickLegLeft : LegLeft).LoadAsset(), 0.0005f);
            rightLeg = NewRenderer("RightLeg", root.transform, (takeTheL ? KickLegRight : LegRight).LoadAsset(), 0.0005f);
            parts.Add(leftLeg);
            parts.Add(rightLeg);
        }

        // Same material as the body, so it takes the player's colour (and any change to it, like camouflage).
        foreach (var part in parts)
        {
            part.sharedMaterial = bodySprite.material;
        }

        // The tongue keeps its own pink: it is not drawn with the body's material.
        SpriteRenderer? tongue = null;
        if (neymar)
        {
            tongue = NewRenderer("Tongue", root.transform, Tongue.LoadAsset(), -0.0007f);
        }

        // The dab's visor shine, in its own colours like the tongue.
        SpriteRenderer? dabShine = null;
        if (dab)
        {
            dabShine = NewRenderer("DabShine", root.transform, DabShine.LoadAsset(), -0.0007f);
        }

        // Drawn where the body is drawn, and cut by the same mask (the meeting portrait is masked).
        var renderers = parts.Append(highlight).Concat(tongue ? [tongue!] : []).Concat(dabShine ? [dabShine!] : [])
            .ToArray();
        foreach (var renderer in renderers)
        {
            renderer.sortingLayerID = bodySprite.sortingLayerID;
            renderer.sortingOrder = bodySprite.sortingOrder;
            renderer.maskInteraction = bodySprite.maskInteraction;
        }

        var limbs = new EmoteLimbs(leftArm, rightArm, leftLeg, rightLeg, leftGoggle, rightGoggle, tongue)
        {
            Body = body,
            Highlight = highlight,
            DabShine = dabShine,
        };

        var hidden = OutfitRenderers(cosmetics);

        var time = 0f;

        // Plays until it is stopped: by moving, by choosing it again, or by the game (meeting, death...).
        var duration = float.PositiveInfinity;
        var stoppedByMoving = false;
        Vector2 startPosition = player.transform.position;

        while (true)
        {
            if (MustStop(player, inMeeting, wasDead, icon) || stoppedByMoving)
            {
                break;
            }

            // The one who moves the player decides when moving cancels it: the owner, or the Puppeteer controlling
            // them. Everyone else follows the stop message.
            if (!inMeeting && time > 0.15f && DecidesMovement(player) &&
                ((player.MyPhysics && player.MyPhysics.body && player.MyPhysics.body.velocity.sqrMagnitude > 0.01f) ||
                 ((Vector2)player.transform.position - startPosition).sqrMagnitude > 0.05f * 0.05f))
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
                renderer.color = renderer.color.SetAlpha(alpha * limbs.Fade.GetValueOrDefault(renderer, 1f));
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
        Current.Remove(playerId);

        if (Pending.Remove(playerId, out var next) && player && player.Data && !player.Data.Disconnected)
        {
            Begin(player, next);
        }
    }

    private static bool DecidesMovement(PlayerControl player)
    {
        var local = PlayerControl.LocalPlayer;
        if (PuppeteerControlState.IsControlled(player.PlayerId, out var controllerId))
        {
            return local && controllerId == local.PlayerId;
        }

        return player.AmOwner;
    }

    private sealed record EmoteLimbs(
        SpriteRenderer Left,
        SpriteRenderer Right,
        SpriteRenderer? LeftLeg,
        SpriteRenderer? RightLeg,
        SpriteRenderer? LeftGoggle,
        SpriteRenderer? RightGoggle,
        SpriteRenderer? Tongue)
    {
        public SpriteRenderer? Body { get; init; }
        public SpriteRenderer? Highlight { get; init; }
        public SpriteRenderer? DabShine { get; init; }

        // How visible each part is on top of the player's own visibility.
        public Dictionary<SpriteRenderer, float> Fade { get; } = new();
    }

    private static void Animate(LilWindEmote emote, float time, float duration, Transform root, EmoteLimbs limbs)
    {
        var left = limbs.Left.transform;
        var right = limbs.Right.transform;
        switch (emote)
        {
            case LilWindEmote.TakeTheL:
            {
                // The "L" on the forehead, hopping from foot to foot while the other leg kicks out to the side.
                var beat = time / TakeTheLBeat;
                var step = Mathf.FloorToInt(beat);
                var phase = beat - step;
                var kick = Mathf.Sin(phase * Mathf.PI);
                var leftKicks = step % 2 == 0;
                const float popTime = 0.12f;
                var pop = Mathf.Clamp01(time / popTime);

                if (limbs.LeftLeg && limbs.RightLeg)
                {
                    const float kickAngle = 30f;
                    SetLeg(limbs.LeftLeg!.transform, HipLeft, leftKicks ? -kickAngle * kick : 0f);
                    SetLeg(limbs.RightLeg!.transform, HipRight, leftKicks ? 0f : kickAngle * kick);
                }

                // The hand stays on the forehead, bobbing a little with each hop.
                left.localPosition = new Vector3(LHandPosition.x, LHandPosition.y - (kick * 0.03f), -0.001f);
                left.localRotation = Quaternion.Euler(0f, 0f, (leftKicks ? 1f : -1f) * kick * 4f);
                left.localScale = Vector3.one * (LHandScale * pop);

                // Only the "L" hand is shown.
                limbs.Fade[limbs.Right] = 0f;

                // A hop on every step and a sway towards the standing leg.
                root.localPosition += new Vector3((leftKicks ? 1f : -1f) * kick * 0.05f, kick * 0.07f, 0f);
                root.localRotation = Quaternion.Euler(0f, 0f, (leftKicks ? -1f : 1f) * kick * 3f);
                break;
            }

            case LilWindEmote.Dab:
            {
                // Stands for a moment, snaps into a dab, holds it, then dabs to the other side, again and again.
                limbs.Fade[limbs.Left] = 0f;
                limbs.Fade[limbs.Right] = 0f;
                if (!limbs.Body || !limbs.Highlight || !limbs.DabShine)
                {
                    break;
                }

                var cycle = time / DabHold;
                var count = Mathf.FloorToInt(cycle);
                var since = time - (count * DabHold);
                var standing = since < DabSnap;
                limbs.Body!.sprite = standing ? FrontBody.LoadAsset() : DabBody.LoadAsset();
                limbs.Fade[limbs.Highlight!] = standing ? 1f : 0f;
                limbs.Fade[limbs.DabShine!] = standing ? 0f : 1f;

                // A small squash as the dab lands, settling back.
                var land = standing ? 0f : Mathf.Clamp01((since - DabSnap) / 0.18f);
                var punch = Mathf.Sin(land * Mathf.PI) * (1f - land);
                var side = count % 2 == 0 ? 1f : -1f;
                var scale = root.localScale;
                root.localScale = new Vector3(scale.x * side * (1f + (punch * 0.06f)), scale.y * (1f - (punch * 0.05f)),
                    scale.z);
                break;
            }

            case LilWindEmote.Neymar:
            {
                // Thumbs in the ears, fingers wiggling, tongue out, swaying from side to side.
                const float popTime = 0.12f;
                var pop = Mathf.Clamp01(time / popTime);
                var frame = Mathf.FloorToInt(time / WiggleFrame);
                var handA = TauntHandA.LoadAsset();
                var handB = TauntHandB.LoadAsset();

                // The hands wiggle in turn.
                limbs.Left.sprite = frame % 2 == 0 ? handA : handB;
                limbs.Right.sprite = frame % 2 == 0 ? handB : handA;

                var sway = Mathf.Sin(time * Mathf.PI * 2f * 1.1f);

                // The hands lean forward and back on the thumbs: turning towards the camera narrows them, and they
                // tip a little as they go. The two hands lean in turn.
                var leanLeft = Mathf.Sin(time * Mathf.PI * 2f * 0.9f);
                var leanRight = Mathf.Sin((time * Mathf.PI * 2f * 0.9f) + Mathf.PI);

                // The right hand is the left one mirrored, so its thumb points at the head too.
                SetEarHand(left, EarLeft, 1f, leanLeft, sway, pop);
                SetEarHand(right, EarRight, -1f, leanRight, sway, pop);

                if (limbs.Tongue)
                {
                    // Pokes out, then wobbles.
                    var stretch = 1f + (Mathf.Sin(time * Mathf.PI * 2f * 2.5f) * 0.1f);
                    var tongueLength = pop * stretch;
                    var tongueTransform = limbs.Tongue!.transform;
                    var height = limbs.Tongue.sprite.bounds.size.y;

                    // Kept hanging from its top edge, under the visor.
                    tongueTransform.localPosition = new Vector3(TonguePosition.x,
                        TonguePosition.y + (height * (1f - tongueLength) / 2f), -0.0007f);
                    tongueTransform.localScale = new Vector3(pop, tongueLength, 1f);
                    tongueTransform.localRotation = Quaternion.Euler(0f, 0f, sway * -4f);
                }

                root.localRotation = Quaternion.Euler(0f, 0f, sway * 4f);
                root.localPosition += new Vector3(0f, Mathf.Abs(sway) * 0.03f, 0f);
                break;
            }

            case LilWindEmote.Griddy:
            {
                // Heel taps on alternating legs. The hands make finger goggles on the visor, then drop without
                // turning the wrist, so they hang upside down and close into a fist (seen from the thumb).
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

                // Hands go up to the visor and back down, again and again, sliding smoothly.
                const float popTime = 0.12f;
                var pop = Mathf.Clamp01(Mathf.Min(time, duration - time) / popTime);
                var wave = 0.5f - (0.5f * Mathf.Cos(time / GriddyHandCycle * Mathf.PI * 2f));
                var up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.85f, wave));
                var goggleFade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.8f, up));

                // Down at the sides, close to the body, pumping with the legs.
                var swing = Mathf.Sin(beat * Mathf.PI) * (1f - up);
                const float pump = 0.18f;
                const float sideX = 0.95f;
                var downLeft = new Vector2(-sideX, HandOffset.y - 0.08f + (swing * pump));
                var downRight = new Vector2(sideX, HandOffset.y - 0.08f - (swing * pump));
                var shake = hop * 0.03f * up;
                var leftPos = Vector2.Lerp(downLeft, GoggleLeft, up) + new Vector2(0f, -shake);
                var rightPos = Vector2.Lerp(downRight, GoggleRight, up) + new Vector2(0f, -shake);

                // A small arc outwards on the way, so the hands don't slide in a straight line.
                var arc = Mathf.Sin(up * Mathf.PI) * 0.12f;
                leftPos.x -= arc;
                rightPos.x += arc;

                // The fist is drawn on a slant; at the bottom it is turned to point straight down.
                const float fistDown = 17f;
                var leftRot = Quaternion.Euler(0f, 0f, -fistDown * (1f - up));
                var rightRot = Quaternion.Euler(0f, 0f, fistDown * (1f - up));

                // Upright at the visor, flipped top to bottom at the sides (the ring still faces the body).
                var scale = new Vector3(pop, pop * Mathf.Cos((1f - up) * Mathf.PI), 1f);

                foreach (var (hand, pos, rot, z) in new[]
                         {
                             (limbs.Left, leftPos, leftRot, -0.001f), (limbs.Right, rightPos, rightRot, -0.001f),
                             (limbs.LeftGoggle, leftPos, leftRot, -0.0011f),
                             (limbs.RightGoggle, rightPos, rightRot, -0.0011f),
                         })
                {
                    if (!hand)
                    {
                        continue;
                    }

                    hand!.transform.localPosition = new Vector3(pos.x, pos.y, z);
                    hand.transform.localRotation = rot;
                    hand.transform.localScale = scale;
                }

                limbs.Fade[limbs.Left] = 1f - goggleFade;
                limbs.Fade[limbs.Right] = 1f - goggleFade;
                if (limbs.LeftGoggle && limbs.RightGoggle)
                {
                    limbs.Fade[limbs.LeftGoggle!] = goggleFade;
                    limbs.Fade[limbs.RightGoggle!] = goggleFade;
                }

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

    // Places a hand with its thumb tip on the ear and leans it around that point.
    private static void SetEarHand(Transform hand, Vector2 ear, float side, float lean, float sway, float pop)
    {
        var scale = new Vector3(side * pop * (0.85f + (0.15f * lean)), pop, 1f);
        var rotation = Quaternion.Euler(0f, 0f, (-side * ((lean * 12f) + 6f)) + (sway * 3f));
        var tip = rotation * new Vector3(ThumbTip.x * scale.x, ThumbTip.y * scale.y, 0f);
        hand.localPosition = new Vector3(ear.x - tip.x, ear.y - tip.y, -0.001f);
        hand.localRotation = rotation;
        hand.localScale = scale;
    }

    // Turns a leg around its hip: the leg images are the size of the body, so they turn around its middle unless moved.
    private static void SetLeg(Transform leg, Vector2 hip, float angle)
    {
        var rotation = Quaternion.Euler(0f, 0f, angle);
        var offset = hip - (Vector2)(rotation * hip);
        leg.localPosition = new Vector3(offset.x, offset.y, 0.0005f);
        leg.localRotation = rotation;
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
