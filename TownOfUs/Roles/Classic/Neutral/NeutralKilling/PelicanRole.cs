using AmongUs.GameOptions;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Networking;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using Reactor.Networking.Attributes;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modules;
using TownOfUs.Networking;
using TownOfUs.Options.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Roles.Neutral;

/// <summary>
/// Swallows players instead of killing them. A swallowed player is alive but hidden off the map with
/// <see cref="PelicanSwallowedModifier"/>, which is added on every client by <see cref="RpcSwallow"/>.
/// </summary>
public sealed class PelicanRole(IntPtr cppPtr)
    : NeutralRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    public override void SpawnTaskHeader(PlayerControl playerControl)
    {
        if (!playerControl.AmOwner)
        {
            return;
        }

        ImportantTextTask orCreateTask = PlayerTask.GetOrCreateTask<ImportantTextTask>(playerControl, 0);
        orCreateTask.Text =
            $"{TownOfUsColors.Neutral.ToTextColor()}{MiraLocaleManager.Get("NeutralKillingTaskHeader")}</color>";
        orCreateTask.name = "NeutralRoleText";
    }

    /// <summary>Where the Pelican last stood alive; swallowed players are let out here. Kept on every client.</summary>
    public Vector2 LastPosition { get; set; }

    /// <summary>True only while <see cref="RpcSwallow"/> runs the protections, so other handlers can tell.</summary>
    public static bool IsSwallowInProgress { get; private set; }

    /// <summary>True when the last swallow run on this client was stopped by a protection.</summary>
    public static bool LastSwallowBlocked { get; private set; }

    public DoomableType DoomHintType => DoomableType.Death;
    public string IdPart => "Pelican";

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities =>
    [
        new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Swallow", "Swallow"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Interaction"),
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Swallow.WikiDescription"),
            LilWindAssets.PelicanSwallowButton),
    ];

    public Color RoleColor => TownOfUsColors.Pelican;
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;
    public RoleAlignment RoleAlignment => RoleAlignment.NeutralKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.PelicanIcon, "TouMira.Role.Neutral.Pelican", 1.45f),
        CanUseVent = OptionGroupSingleton<PelicanOptions>.Instance.CanVent,
        IntroSound = LilWindAssets.PelicanIntroSound,
        Icon = LilWindAssets.PelicanIcon,
        OptionsScreenshot = TouBanners.NeutralRoleBanner,
        GhostRole = (RoleTypes)RoleId.Get<NeutralGhostRole>()
    };

    public bool HasImpostorVision => OptionGroupSingleton<PelicanOptions>.Instance.ImpostorVision;

    public bool WinConditionMet()
    {
        var count = CustomRoleUtils.GetActiveRolesOfType<PelicanRole>().Count(x => !x.Player.HasDied());
        if (MiscUtils.KillersAliveCount > count || MiscUtils.KillersAliveCount == 0)
        {
            return false;
        }

        return count >= MiscUtils.GetImpactfulLivingPlayers().Count - count;
    }

    public override void Initialize(PlayerControl player)
    {
        RoleBehaviourStubs.Initialize(this, player);
        LastPosition = player.transform.position;
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);
    }

    public override bool DidWin(GameOverReason gameOverReason)
    {
        return WinConditionMet();
    }

    public override bool CanUse(IUsable usable)
    {
        if (!GameManager.Instance.LogicUsables.CanUse(usable, Player))
        {
            return false;
        }

        var console = usable.TryCast<Console>()!;
        return console == null || console.AllowImpostor;
    }

    private bool _fullBellySent;

    public void FixedUpdate()
    {
        if (Player && !Player.HasDied() && !Player.inVent && ShipStatus.Instance)
        {
            LastPosition = Player.transform.position;
        }

        CheckFullBelly();
    }

    /// <summary>
    /// On the Pelican's client: once nobody else is left outside a belly, the swallowed players die now,
    /// so the usual end-of-game check can see the Pelican won.
    /// </summary>
    private void CheckFullBelly()
    {
        if (_fullBellySent || !Player || !Player.AmOwner || Player.HasDied() || MeetingHud.Instance ||
            ExileController.Instance || !ShipStatus.Instance)
        {
            return;
        }

        var swallowed = SwallowedBy(Player.PlayerId).Where(x => !x.HasDied()).ToList();
        if (swallowed.Count == 0)
        {
            return;
        }

        var othersOutside = PlayerControl.AllPlayerControls.ToArray().Count(x =>
            x && x.Data && !x.Data.Disconnected && !x.HasDied() && !IsSwallowed(x) && x.Data.Role is not PelicanRole);
        if (othersOutside > 0)
        {
            return;
        }

        _fullBellySent = true;
        Player.RpcSpecialMultiMurder(swallowed, MeetingCheck.OutsideMeeting, true, ignoreShields: true,
            resetKillTimer: false, createDeadBody: false, teleportMurderer: false, showKillAnim: false,
            causeOfDeath: "Swallowed");
    }

    public static bool IsSwallowed(PlayerControl? player)
    {
        return player && player!.HasModifier<PelicanSwallowedModifier>();
    }

    public static List<PlayerControl> SwallowedBy(byte pelicanId)
    {
        return PlayerControl.AllPlayerControls.ToArray()
            .Where(x => x && x.TryGetModifier<PelicanSwallowedModifier>(out var mod) && mod.PelicanId == pelicanId)
            .ToList();
    }

    public static bool CanSwallowMore(PlayerControl pelican)
    {
        var max = (int)OptionGroupSingleton<PelicanOptions>.Instance.MaxSwallowed;
        return max <= 0 || SwallowedBy(pelican.PlayerId).Count < max;
    }

    public static bool CanBeSwallowed(PlayerControl? target)
    {
        return target && target!.Data && !target.Data.Disconnected && !target.HasDied() && !IsSwallowed(target);
    }

    [MethodRpc((uint)TownOfUsRpc.PelicanSwallow)]
    public static void RpcSwallow(PlayerControl pelican, PlayerControl target)
    {
        LastSwallowBlocked = true;
        if (LobbyBehaviour.Instance || pelican.Data.Role is not PelicanRole || pelican.HasDied() ||
            pelican == target || !CanBeSwallowed(target) || !CanSwallowMore(pelican))
        {
            MiscUtils.RunAnticheatWarning(pelican);
            return;
        }

        // No local meeting check here: a swallow sent just before a meeting must land on every client alike,
        // or the Pelican's client would keep a swallowed player the host never kills. The host's meeting
        // kill runs seconds later and still finds them.

        // A swallow is an attack: shields, Veteran alerts and Schrödinger's Cat all get their say.
        IsSwallowInProgress = true;
        var ev = new BeforeMurderEvent(pelican, target, false, false, MeetingCheck.OutsideMeeting);
        try
        {
            ev.InvokeEvent();
        }
        finally
        {
            IsSwallowInProgress = false;
        }

        LastSwallowBlocked = ev.IsCancelled;
        if (ev.IsCancelled)
        {
            return;
        }

        // Every observer receives the swallow, but only the participants play the animation.
        LilWindEmotes.StopLocal(pelican);
        LilWindEmotes.StopLocal(target);
        // The modifier is queued until FixedUpdate, so IsSwallowed is still false here.
        if (target.AddModifier<PelicanSwallowedModifier>(pelican.PlayerId) != null)
            Modules.LooperSession.Cancel(target);

        if (pelican.AmOwner || target.AmOwner)
        {
            TouAudio.PlaySound(LilWindAssets.PelicanSwallowSound);
        }
    }
}
