using MiraAPI.GameEnd;
using TownOfUs.GameOver;
using TownOfUs.Modules.LilWindRoles;
using AmongUs.GameOptions;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using TownOfUs.Roles.Other;
using UnityEngine;

namespace TownOfUs.Roles.Neutral;

public sealed class LooperRole(IntPtr cppPtr)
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

    public DoomableType DoomHintType => DoomableType.Death;
    public string IdPart => "Looper";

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
            return [
                new(MiraLocaleManager.Get("TownOfUsMira.Role.LooperSave"),
                    MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
                    MiraLocaleManager.Get("TownOfUsMira.Role.LooperSave.WikiDescription"), LilWindAssets.LooperSaveButton),
                new(MiraLocaleManager.Get("TownOfUsMira.Role.LooperReturn"),
                    MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
                    MiraLocaleManager.Get("TownOfUsMira.Role.LooperReturn.WikiDescription"), LilWindAssets.LooperReturnButton)
            ];
        }
    }

    public Color RoleColor => TownOfUsColors.Looper;
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;
    public RoleAlignment RoleAlignment => RoleAlignment.NeutralKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.LooperIcon, "TouMira.Role.Neutral.Looper", 1.45f),
        CanUseVent = false,
        MaxRoleCount = 1,
        Icon = LilWindAssets.LooperIcon,
        IntroSound = LilWindAssets.LooperIntroSound,
        OptionsScreenshot = TouBanners.NeutralRoleBanner,
        GhostRole = (RoleTypes)RoleId.Get<NeutralGhostRole>()
    };

    public bool HasImpostorVision => true;

    public bool WinConditionMet()
    {
        return LooperState.IsLastAlive(Player && Player.Data && !Player.Data.Disconnected &&
            !Player.HasDied() && Player.Data.Role is LooperRole,
            Helpers.GetAlivePlayers().Count(p => p.Data.Role is not SpectatorRole && !p.Data.Disconnected));
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        Modules.LooperSession.Cancel(targetPlayer);
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);
    }

    public override bool DidWin(GameOverReason gameOverReason)
    {
        return gameOverReason == CustomGameOver.GameOverReason<NeutralGameOver>() && WinConditionMet();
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
}
