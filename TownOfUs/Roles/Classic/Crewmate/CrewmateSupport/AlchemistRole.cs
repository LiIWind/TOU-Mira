using System.Text;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using Reactor.Networking.Attributes;
using TownOfUs.Buttons.Crewmate;
using TownOfUs.Events.Crewmate;
using TownOfUs.Interfaces;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Roles.Crewmate;

/// <summary>
/// Gathers ingredients (Catalyst from tasks, Decay from bodies, Essence from fixing sabotages) and brews potions.
/// <see cref="Ingredients"/> and <see cref="Selected"/> only matter on the Alchemist's own client.
/// </summary>
public sealed class AlchemistRole(IntPtr cppPtr) : CrewmateRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    public AlchemistIngredients Ingredients { get; set; }
    public AlchemistPotion Selected { get; set; } = AlchemistPotion.Shield;

    /// <summary>Set when the Alchemist touched a sabotage console while the sabotage was on.</summary>
    public bool TouchedSabotage { get; set; }

    /// <summary>Bodies (by player id) already used for a Decay vial; each body gives one.</summary>
    [HideFromIl2Cpp]
    public HashSet<byte> UsedBodies { get; } = [];

    public DoomableType DoomHintType => DoomableType.Trickster;
    public string IdPart => "Alchemist";

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    public Color RoleColor => TownOfUsColors.Alchemist;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;
    public RoleAlignment RoleAlignment => RoleAlignment.CrewmateSupport;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.AlchemistIcon, "TouMira.Role.Crewmate.Alchemist", 1.45f),
        Icon = LilWindAssets.AlchemistIcon,
        IntroSound = LilWindAssets.AlchemistIntroSound,
        OptionsScreenshot = TouBanners.CrewmateRoleBanner,
    };

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities =>
    [
        new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Collect", "Collect"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Collect.WikiDescription"),
            LilWindAssets.AlchemistCollectButton),
        new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Brew", "Brew"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Brew.WikiDescription"),
            LilWindAssets.AlchemistBrewButton),
    ];

    public override void Initialize(PlayerControl player)
    {
        RoleBehaviourStubs.Initialize(this, player);
        Ingredients = default;
        Selected = AlchemistPotion.Shield;
        TouchedSabotage = false;
        UsedBodies.Clear();
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);
    }

    public static bool HasSabotageTask(PlayerControl player)
    {
        return player.myTasks.ToArray().Any(x => x && x.TryCast<SabotageTask>() != null);
    }

    public void FixedUpdate()
    {
        if (!Player || !Player.AmOwner || Player.HasDied() || !TouchedSabotage || HasSabotageTask(Player))
        {
            return;
        }

        // The sabotage the Alchemist worked on is over.
        TouchedSabotage = false;
        AddIngredients(new AlchemistIngredients(0, 0, 1));
    }

    public void AddIngredients(AlchemistIngredients extra)
    {
        Ingredients = new AlchemistIngredients(Ingredients.Catalyst + extra.Catalyst, Ingredients.Decay + extra.Decay,
            Ingredients.Essence + extra.Essence);
        if (Player.AmOwner)
        {
            CustomButtonSingleton<AlchemistBrewButton>.Instance.RefreshName();
        }
    }

    public static string IngredientsText(AlchemistIngredients have)
    {
        return MiraLocaleManager.Get("TownOfUsMira.Role.AlchemistIngredients")
            .Replace("<catalyst>", have.Catalyst.ToString(TownOfUsPlugin.Culture))
            .Replace("<decay>", have.Decay.ToString(TownOfUsPlugin.Culture))
            .Replace("<essence>", have.Essence.ToString(TownOfUsPlugin.Culture));
    }

    public static string PotionName(AlchemistPotion potion)
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.AlchemistPotion{potion}", potion.ToString());
    }

    [HideFromIl2Cpp]
    public StringBuilder SetTabText()
    {
        var text = ITownOfUsRole.SetNewTabText(this);
        text.AppendLine(TownOfUsPlugin.Culture, $"<size=70%>{IngredientsText(Ingredients)}</size>");
        return text;
    }

    [MethodRpc((uint)TownOfUsRpc.AlchemistShield)]
    public static void RpcShield(PlayerControl alchemist)
    {
        if (MeetingHud.Instance || ExileController.Instance) return;
        if (alchemist.Data.Role is not AlchemistRole || alchemist.HasDied())
        {
            MiscUtils.RunAnticheatWarning(alchemist);
            return;
        }

        if (!alchemist.GetModifierComponent().HasModifier<AlchemistShieldModifier>(checkInactive: true))
        {
            alchemist.AddModifier<AlchemistShieldModifier>();
        }
    }

    // Sheriff and Officer stop at the shield before sending a murder request.
    internal static void NotifyShieldedShot(PlayerControl target)
    {
        if (target.HasModifier<AlchemistShieldModifier>())
        {
            RpcShieldedShot(PlayerControl.LocalPlayer, target);
        }
    }

    [MethodRpc((uint)TownOfUsRpc.AlchemistShieldedShot)]
    public static void RpcShieldedShot(PlayerControl source, PlayerControl target)
    {
        if (LobbyBehaviour.Instance || MeetingHud.Instance || ExileController.Instance ||
            !source || !target || source == target || (!source.AmOwner && !target.AmOwner) ||
            source.Data?.Role is not (SheriffRole or OfficerRole) || target.Data?.Role is not AlchemistRole ||
            source.HasDied() || target.HasDied() || !target.TryGetModifier<AlchemistShieldModifier>(out var shield))
        {
            return;
        }

        AlchemistEvents.ShowBlockedAttack(source, shield);
    }

    internal static bool CanWarp(PlayerControl player) =>
        player && player.Data && !player.Data.Disconnected && !player.HasDied() &&
        !player.inVent && !player.walkingToVent && !player.onLadder && !player.inMovingPlat &&
        !PelicanRole.IsSwallowed(player) && !player.HasModifierOfType<IUntransportable>();

    [MethodRpc((uint)TownOfUsRpc.AlchemistWarp)]
    public static void RpcWarp(PlayerControl alchemist, PlayerControl target, Vector2 alchemistPos, Vector2 targetPos)
    {
        if (alchemist.Data.Role is not AlchemistRole || alchemist.HasDied())
        {
            MiscUtils.RunAnticheatWarning(alchemist);
            return;
        }

        if (MeetingHud.Instance || ExileController.Instance || target == alchemist ||
            !CanWarp(alchemist) || !CanWarp(target))
        {
            return;
        }

        if (alchemist.AmOwner)
        {
            alchemist.NetTransform.RpcSnapTo(targetPos);
        }
        else if (target.AmOwner)
        {
            if (Minigame.Instance)
            {
                Minigame.Instance.Close();
            }

            target.NetTransform.RpcSnapTo(alchemistPos);
        }
    }
}
