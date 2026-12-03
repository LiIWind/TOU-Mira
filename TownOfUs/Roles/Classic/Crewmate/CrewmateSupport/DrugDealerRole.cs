using Il2CppInterop.Runtime.Attributes;
using MiraAPI.Modifiers;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Roles.Other;
using UnityEngine;

namespace TownOfUs.Roles.Crewmate;

public sealed class DrugDealerRole(IntPtr cppPtr) : CrewmateRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    public override bool IsAffectedByComms => false;
    public DoomableType DoomHintType => DoomableType.Trickster;
    public string IdPart => "DrugDealer";

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    public Color RoleColor => TownOfUsColors.DrugDealer;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;
    public RoleAlignment RoleAlignment => RoleAlignment.CrewmateSupport;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(TouRoleIcons.Poisoner, "TouMira.Role.Crewmate.DrugDealer", 1.45f),
        Icon = TouRoleIcons.Poisoner,
        OptionsScreenshot = TouBanners.CrewmateRoleBanner,
        IntroSound = TouAudio.PotionIntro
    };

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities { get; } =
    [
        new(MiraLocaleManager.Get("TownOfUsMira.Role.DrugDealerDrug", "Drug"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
            MiraLocaleManager.Get("TownOfUsMira.Role.DrugDealerDrug.WikiDescription"),
            TouCrewAssets.RoleblockSprite),
        new(MiraLocaleManager.Get("TownOfUsMira.Role.DrugDealerSwap", "Change Substance"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
            MiraLocaleManager.Get("TownOfUsMira.Role.DrugDealerSwap.WikiDescription"),
            TouCrewAssets.SpillSprite)
    ];

    /// <summary>
    /// Players who died this round stay in the list, so it does not tell who is dead.
    /// </summary>
    public static bool CanDrug(PlayerControl player)
    {
        return player && player.Data && !player.Data.Disconnected && !player.DiedOtherRound() &&
               player.Data.Role is not SpectatorRole;
    }

    public static string GetDrugName(DrugType drug)
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.DrugDealer{drug}");
    }

    [MethodRpc((uint)TownOfUsRpc.GiveDrug)]
    public static void RpcGiveDrug(PlayerControl dealer, byte targetId, int drugId)
    {
        var drug = (DrugType)drugId;
        if (dealer.Data.Role is not DrugDealerRole || !Enum.IsDefined(drug))
        {
            MiscUtils.RunAnticheatWarning(dealer);
            return;
        }

        var target = MiscUtils.PlayerById(targetId);
        if (!target || MeetingHud.Instance || ExileController.Instance)
        {
            return;
        }

        var drugName = GetDrugName(drug);
        if (dealer.AmOwner)
        {
            ShowNotification(MiraLocaleManager.Get("TownOfUsMira.Role.DrugDealerGiven")
                .Replace("<player>", target!.Data.PlayerName).Replace("<drug>", drugName));
        }

        if (target!.HasDied())
        {
            return;
        }

        foreach (var old in target.GetModifiers<DrugModifier>().ToArray())
        {
            target.RemoveModifier(old);
        }

        target.AddModifier<DrugModifier>(drug);

        if (target.AmOwner)
        {
            ShowNotification(MiraLocaleManager.Get("TownOfUsMira.Role.DrugDealerReceived").Replace("<drug>", drugName) +
                             "\n" + MiraLocaleManager.Get($"TownOfUsMira.Role.DrugDealer{drug}Description"));
        }
    }

    private static void ShowNotification(string message)
    {
        var notif = Helpers.CreateAndShowNotification($"<b>{message}</b>", Color.white, new Vector3(0f, 1f, -20f),
            spr: TouRoleIcons.Poisoner);
        notif.AdjustNotification();
    }
}
