using System.Collections;
using System.Text;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Networking;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using TownOfUs.Buttons.Impostor;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Roles.Impostor;

/// <summary>
/// Marks a player with its own button, then strikes: teleports to the marked player and kills them
/// (or, with <see cref="NinjaOptions.PlayersTeleportToNinja"/>, pulls them over and kills them on the spot).
/// <see cref="Marked"/> lives only on the Ninja's own client; the strike goes through normal murder RPCs.
/// </summary>
public sealed class NinjaRole(IntPtr cppPtr) : ImpostorRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    public DoomableType DoomHintType => DoomableType.Relentless;
    public string IdPart => "Ninja";

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    public static string MarkedString = MiraLocaleManager.Get("TownOfUsMira.Role.NinjaTabMarkedPlayer");

    public Color RoleColor => TownOfUsColors.Impostor;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;
    public RoleAlignment RoleAlignment => RoleAlignment.ImpostorKilling;

    [HideFromIl2Cpp] public PlayerControl? Marked { get; set; }

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.NinjaIcon, "TouMira.Role.Impostor.Ninja", 1.45f),
        Icon = LilWindAssets.NinjaIcon,
        IntroSound = LilWindAssets.NinjaSound,
        OptionsScreenshot = TouBanners.ImpostorRoleBanner,
        CanUseVent = OptionGroupSingleton<NinjaOptions>.Instance.CanVent
    };

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities =>
    [
        new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Mark", "Mark"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Interaction"),
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Mark.WikiDescription"),
            LilWindAssets.NinjaMarkButton),
        new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Strike", "Strike"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Strike.WikiDescription"),
            LilWindAssets.NinjaStrikeButton)
    ];

    public void LobbyStart()
    {
        Clear();
    }

    [HideFromIl2Cpp]
    public StringBuilder SetTabText()
    {
        var stringB = ITownOfUsRole.SetNewTabText(this);

        if (Marked && Marked != null)
        {
            stringB.Append(TownOfUsPlugin.Culture,
                $"\n<b>{MarkedString.Replace("<player>", $"{Marked.Data.Color.ToTextColor()}{Marked.Data.PlayerName}</color>")}</b>");
        }

        return stringB;
    }

    public override void OnVotingComplete()
    {
        RoleBehaviourStubs.OnVotingComplete(this);
        Clear();
    }

    public override void Initialize(PlayerControl player)
    {
        RoleBehaviourStubs.Initialize(this, player);
        MarkedString = MiraLocaleManager.Get("TownOfUsMira.Role.NinjaTabMarkedPlayer");
        Clear();
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);
        Clear();
    }

    /// <summary>Forgets the mark and shows the Mark button again.</summary>
    public void Clear()
    {
        Marked = null;
        if (Player && Player.AmOwner)
        {
            CustomButtonSingleton<NinjaMarkButton>.Instance.SetActive(true, this);
            CustomButtonSingleton<NinjaStrikeButton>.Instance.SetActive(false, this);
        }
    }

    public void FixedUpdate()
    {
        if (Player && Player.AmOwner && Marked is not null)
        {
            CheckDeadMarked();
        }
    }

    public void CheckDeadMarked()
    {
        if (Marked is not null && (!Marked || !Marked.Data || Marked.Data.Disconnected || Marked.HasDied() ||
                                   SchrodingerCatRole.IsAlliedWith(Marked, Player)))
        {
            Clear();
        }
    }

    /// <summary>Whether the Ninja can strike <paramref name="target"/> right now.</summary>
    public static bool CanStrike(PlayerControl ninja, PlayerControl? target)
    {
        return target != null && target.Data != null && !target.Data.Disconnected && !target.HasDied() &&
               !target.inVent && !target.inMovingPlat && !target.onLadder && !ninja.inVent &&
               !ninja.inMovingPlat && !ninja.onLadder && !PelicanRole.IsSwallowed(target) &&
               !MeetingHud.Instance && !ExileController.Instance;
    }

    /// <summary>Runs on the Ninja's client.</summary>
    public static void Strike(PlayerControl ninja, PlayerControl target)
    {
        if (ninja.Data.Role is not NinjaRole || !CanStrike(ninja, target))
        {
            return;
        }

        if (OptionGroupSingleton<NinjaOptions>.Instance.PlayersTeleportToNinja)
        {
            RpcNinjaPull(ninja, target, ninja.transform.position);
            Coroutines.Start(CoKillPulled(ninja, target));
        }
        else
        {
            // A kill from any distance: the murder snaps the Ninja onto the victim.
            ninja.RpcCustomMurder(target, MeetingCheck.OutsideMeeting, teleportMurderer: true);
        }
    }

    private static IEnumerator CoKillPulled(PlayerControl ninja, PlayerControl target)
    {
        yield return new WaitForSeconds(0.15f);
        if (ninja.HasDied() || target.HasDied() || MeetingHud.Instance || ExileController.Instance)
        {
            yield break;
        }

        ninja.RpcCustomMurder(target, MeetingCheck.OutsideMeeting, teleportMurderer: false);
    }

    /// <summary>Moves the marked player onto the Ninja on every client.</summary>
    [MethodRpc((uint)TownOfUsRpc.NinjaPull)]
    public static void RpcNinjaPull(PlayerControl ninja, PlayerControl target, Vector2 position)
    {
        if (LobbyBehaviour.Instance || ninja.Data.Role is not NinjaRole)
        {
            MiscUtils.RunAnticheatWarning(ninja);
            return;
        }

        if (target.HasDied() || target.inVent || MeetingHud.Instance || ExileController.Instance)
        {
            return;
        }

        target.NetTransform.SnapTo(position);
    }
}
