using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using TownOfUs.Buttons.Crewmate;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modules.ControlSystem;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Modules.Chronologist;

internal static class ChronologistSession
{
    private static ChronologistOptions Options => OptionGroupSingleton<ChronologistOptions>.Instance;
    private static ChronologistRecorder? recorder;
    private static ChronologistRenderer? renderer;
    private static ReplayClip? clip;
    private static PlayerControl? owner;
    private static ChronologistViewingModifier? viewing;
    private static ChronologistReplayButton? button;
    private static bool inRound;
    private static bool logged;
    private static int? remaining;

    public static void StartRound(bool intro)
    {
        ClearRound();
        if (intro)
        {
            remaining = null;
            logged = false;
        }
        inRound = true;
        Tick(Time.time);
    }

    public static void EndRound()
    {
        inRound = false;
        ClearRound();
    }

    public static void EndGame()
    {
        EndRound();
        remaining = null;
    }

    private static bool Valid(PlayerControl p) =>
        inRound && p && p.Data && p.Data.Role is ChronologistRole && !p.HasDied() &&
        HudManager.InstanceExists && ShipStatus.Instance && !LobbyBehaviour.Instance &&
        !MeetingHud.Instance && !ExileController.Instance && !TimeLordRewindSystem.IsRewinding;

    private static bool Blocked(PlayerControl p) =>
        p.inVent || p.IsInTargetingAnimState() || p.HasModifier<PelicanSwallowedModifier>() ||
        Minigame.Instance || (MapBehaviour.Instance && MapBehaviour.Instance.IsOpen) ||
        PuppeteerControlState.IsControlled(p.PlayerId, out _) ||
        ParasiteControlState.IsControlled(p.PlayerId, out _);

    public static bool Playing => clip != null;

    public static bool IsViewing(PlayerControl player) => viewing != null && player == owner;

    public static bool CanStart()
    {
        var p = PlayerControl.LocalPlayer;
        return clip == null && recorder != null && Valid(p) && p == owner && !Blocked(p) &&
               recorder.Timeline.CanReplay(Time.time, Options.HistorySeconds) &&
               HudManager.Instance.IntroPrefab && HudManager.Instance.IntroPrefab.PlayerPrefab;
    }

    public static void Tick(float now)
    {
        if (!inRound) return;
        try
        {
            var p = PlayerControl.LocalPlayer;
            if (!Valid(p))
            {
                if (recorder != null) ClearRound();
                return;
            }
            if (owner != p || recorder == null)
            {
                ClearRound();
                owner = p;
                recorder = new(Options.HistorySeconds);
            }
            button = CustomButtonSingleton<ChronologistReplayButton>.Instance;
            remaining ??= button.MaxUses;
            if (button.UsesLeft != remaining.Value) button.SetUses(remaining.Value);
            recorder.Capture(now);
            if (clip == null) return;

            var pos = p.transform.position;
            float dx = pos.x - clip.X, dy = pos.y - clip.Y;
            // MiraAPI publishes queued modifiers in FixedUpdate, which may run after several HUD frames.
            if (Blocked(p) || dx * dx + dy * dy > .35f * .35f || viewing == null ||
                !p.GetModifierComponent().HasModifier(viewing.UniqueId, checkInactive: true))
            {
                Interrupt();
                return;
            }

            var time = clip.Start + (now - clip.End);
            if (time >= clip.End)
            {
                StopVisuals(true);
                if (button.EffectActive) button.ResetCooldownAndOrEffect();
                return;
            }
            renderer!.Draw(clip, time);
        }
        catch (Exception ex)
        {
            Report(ex);
            ClearRound();
        }
    }

    public static void TryStart(ChronologistReplayButton source)
    {
        try
        {
            if (!CanStart()) return;
            var now = Time.time;
            var pos = owner!.transform.position;
            recorder!.Capture(now, true);
            clip = recorder.Timeline.Freeze(now, Options.HistorySeconds, pos.x, pos.y, Options.ReplayRadius);
            renderer = new ChronologistRenderer();
            renderer.Draw(clip, clip.Start);
            viewing = owner.AddModifier<ChronologistViewingModifier>()
                ?? throw new InvalidOperationException("Could not add viewing modifier");
            button = source;
            source.ShowViewing(true);
            TouAudio.PlaySound(LilWindAssets.ChronologistReplaySound);
            remaining = source.UsesLeft;
        }
        catch (Exception ex)
        {
            Report(ex);
            StopVisuals();
        }
    }

    private static void Report(Exception ex)
    {
        if (!logged) Error($"Chronologist: {ex}");
        logged = true;
    }

    public static void StopVisuals(bool completed = false)
    {
        var active = clip;
        clip = null;
        if (active == null) return;
        var modifier = viewing;
        viewing = null;
        try
        {
            button?.ShowViewing(false);
            if (completed)
            {
                ChronologistRenderer.FlashDeaths(active, active.End);
                TouAudio.PlaySound(LilWindAssets.ChronologistEndSound);
            }
            else ChronologistRenderer.ClearFlashes();
        }
        catch (Exception ex) { Report(ex); }
        finally
        {
            try { renderer?.Dispose(); }
            finally
            {
                renderer = null;
                modifier?.Release();
            }
        }
    }

    private static void Interrupt()
    {
        StopVisuals();
        if (button is { EffectActive: true }) button.ResetCooldownAndOrEffect();
    }

    public static void ClearRound()
    {
        Interrupt();
        ChronologistRenderer.ClearFlashes();
        recorder = null;
        owner = null;
        button = null;
    }

    internal static void Teleported(byte id) => recorder?.Timeline.Teleported(id);

    public static void Leave(PlayerControl p)
    {
        if (!p || recorder == null) return;
        if (p == owner) ClearRound();
        else recorder.Hide(p.PlayerId, Time.time);
    }

    public static void Death(PlayerControl p, bool kill)
    {
        if (!p || recorder == null) return;
        if (p == owner) ClearRound();
        else if (Valid(PlayerControl.LocalPlayer) && p.Data && !p.Data.Disconnected)
            recorder.Death(p, kill, Time.time);
    }

    public static void Murder(PlayerControl victim, PlayerControl attacker)
    {
        if (recorder != null && Valid(PlayerControl.LocalPlayer) && victim && victim.Data && !victim.Data.Disconnected)
            recorder.Murder(victim, attacker, Time.time);
    }
}
