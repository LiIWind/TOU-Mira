using AmongUs.GameOptions;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Other;
using UnityEngine;

namespace TownOfUs.Roles.Neutral;

public sealed class IcenbergRole(IntPtr cppPtr)
    : NeutralRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    public override void SpawnTaskHeader(PlayerControl playerControl)
    {
        if (!playerControl.AmOwner)
        {
            return;
        }
        ImportantTextTask orCreateTask = PlayerTask.GetOrCreateTask<ImportantTextTask>(playerControl, 0);
        orCreateTask.Text = $"{TownOfUsColors.Neutral.ToTextColor()}{MiraLocaleManager.Get("NeutralKillingTaskHeader")}</color>";
        orCreateTask.name = "NeutralRoleText";
    }

    /// <summary>
    /// Set on every client, so a second Blizzard from the same role is refused everywhere.
    /// </summary>
    public bool BlizzardUsed { get; set; }

    public DoomableType DoomHintType => DoomableType.Death;
    public string IdPart => "Icenberg";

    public string GetAdvancedDescription()
    {
        return
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
            MiscUtils.AppendOptionsText(GetType());
    }

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities
    {
        get
        {
            List<AdvancedWikiAbilityDescription> list =
            [
                new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Freeze", "Freeze"),
                    MiraLocaleManager.Get("MiraApi.AbilityType.Menu"),
                    MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Freeze.WikiDescription"),
                    LilWindAssets.IcenbergFreezeButton)
            ];
            if (OptionGroupSingleton<IcenbergOptions>.Instance.BlizzardEnabled)
            {
                list.Add(new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Blizzard", "Blizzard"),
                    MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
                    MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Blizzard.WikiDescription"),
                    LilWindAssets.IcenbergBlizzardButton));
            }
            return list;
        }
    }

    public Color RoleColor => TownOfUsColors.Icenberg;
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;
    public RoleAlignment RoleAlignment => RoleAlignment.NeutralKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.IcenbergIcon, "TouMira.Role.Neutral.Icenberg", 1.45f),
        CanUseVent = OptionGroupSingleton<IcenbergOptions>.Instance.CanVent,
        IntroSound = LilWindAssets.IcenbergIntroSound,
        Icon = LilWindAssets.IcenbergIcon,
        OptionsScreenshot = TouBanners.NeutralRoleBanner,
        GhostRole = (RoleTypes)RoleId.Get<NeutralGhostRole>()
    };

    public bool HasImpostorVision => OptionGroupSingleton<IcenbergOptions>.Instance.ImpostorVision;

    public bool WinConditionMet()
    {
        var count = CustomRoleUtils.GetActiveRolesOfType<IcenbergRole>().Count(x => !x.Player.HasDied());

        if (MiscUtils.KillersAliveCount > count || MiscUtils.KillersAliveCount == 0)
        {
            return false;
        }

        return count >= MiscUtils.GetImpactfulLivingPlayers().Count - count;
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

    public static bool CanBeFrozen(PlayerControl? player)
    {
        return player && player!.Data && !player.Data.Disconnected && !player.HasDied();
    }

    /// <summary>
    /// Players who died this round stay in the menu, so it does not tell the Icenberg who is dead.
    /// Picking one uses the ability as normal, but nothing happens to them.
    /// </summary>
    public static bool ShownInMenu(PlayerControl? player)
    {
        return player && player!.Data && !player.Data.Disconnected && !player.DiedOtherRound() &&
               player.Data.Role is not SpectatorRole;
    }

    private static bool CanFreezeNow(PlayerControl icenberg)
    {
        return !LobbyBehaviour.Instance && !MeetingHud.Instance && !ExileController.Instance &&
               icenberg && !icenberg.HasDied();
    }

    private static void Freeze(PlayerControl target)
    {
        if (!CanBeFrozen(target))
        {
            return;
        }

        // A new freeze starts the full time again instead of stacking.
        foreach (var old in target.GetModifiers<IcenbergFrozenModifier>().ToArray())
        {
            target.RemoveModifier(old);
        }

        target.AddModifier<IcenbergFrozenModifier>();
    }

    [MethodRpc((uint)TownOfUsRpc.IcenbergFreeze)]
    public static void RpcFreeze(PlayerControl icenberg, PlayerControl target)
    {
        if (icenberg.Data.Role is not IcenbergRole)
        {
            MiscUtils.RunAnticheatWarning(icenberg);
            return;
        }

        if (!CanFreezeNow(icenberg) || !ShownInMenu(target) || target.PlayerId == icenberg.PlayerId)
        {
            return;
        }

        Freeze(target);

        if (icenberg.AmOwner || target.AmOwner)
        {
            TouAudio.PlaySound(LilWindAssets.IcenbergFreezeSound);
        }

        if (icenberg.AmOwner)
        {
            ShowNotification(MiraLocaleManager.Get("TownOfUsMira.Role.IcenbergFreezeNotif")
                .Replace("<player>", $"{TownOfUsColors.Icenberg.ToTextColor()}{target.Data.PlayerName}</color>"));
        }
    }

    [MethodRpc((uint)TownOfUsRpc.IcenbergBlizzard)]
    public static void RpcBlizzard(PlayerControl icenberg)
    {
        if (icenberg.Data.Role is not IcenbergRole role || role.BlizzardUsed ||
            !OptionGroupSingleton<IcenbergOptions>.Instance.BlizzardEnabled)
        {
            MiscUtils.RunAnticheatWarning(icenberg);
            return;
        }

        if (!CanFreezeNow(icenberg))
        {
            return;
        }

        role.BlizzardUsed = true;
        TouAudio.PlaySound(LilWindAssets.IcenbergBlizzardSound);

        foreach (var player in PlayerControl.AllPlayerControls.ToArray())
        {
            if (player.PlayerId != icenberg.PlayerId)
            {
                Freeze(player);
            }
        }

        if (icenberg.AmOwner)
        {
            ShowNotification(MiraLocaleManager.Get("TownOfUsMira.Role.IcenbergBlizzardNotif"));
        }
    }

    private static void ShowNotification(string message)
    {
        var notif = Helpers.CreateAndShowNotification($"<b>{message}</b>", Color.white, new Vector3(0f, 1f, -20f),
            spr: LilWindAssets.IcenbergIcon);
        notif.AdjustNotification();
    }
}
