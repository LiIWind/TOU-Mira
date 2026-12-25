using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using Reactor.Networking.Attributes;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Options.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Roles.Impostor;

/// <summary>
/// Marks a player who then has to kill someone in time or die. <see cref="ActiveTargetId"/> is kept the same
/// on every client: set by <see cref="RpcManipulate"/> and cleared everywhere once the target is free.
/// </summary>
public sealed class ManipulatorRole(IntPtr cppPtr) : ImpostorRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    public const byte NoTarget = 255;

    public byte ActiveTargetId { get; set; } = NoTarget;
    public int ManipulationsDone { get; set; }

    public DoomableType DoomHintType => DoomableType.Trickster;
    public string IdPart => "Manipulator";

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    public Color RoleColor => TownOfUsColors.Impostor;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;
    public RoleAlignment RoleAlignment => RoleAlignment.ImpostorPower;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.ManipulatorIcon, "TouMira.Role.Impostor.Manipulator",
            1.45f),
        Icon = LilWindAssets.ManipulatorIcon,
        IntroSound = LilWindAssets.ManipulatorIntroSound,
        OptionsScreenshot = TouBanners.ImpostorRoleBanner,
    };

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities =>
    [
        new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Manipulate", "Manipulate"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Interaction"),
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Manipulate.WikiDescription"),
            LilWindAssets.ManipulateButton),
    ];

    public override void Initialize(PlayerControl player)
    {
        RoleBehaviourStubs.Initialize(this, player);
        ActiveTargetId = NoTarget;
        ManipulationsDone = 0;
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);
    }

    public PlayerControl? ActiveTarget => ActiveTargetId == NoTarget ? null : MiscUtils.PlayerById(ActiveTargetId);

    public void FixedUpdate()
    {
        if (!Player || Player.Data == null)
        {
            return;
        }

        // Runs on every client: the target died, left the game or is free, so a new manipulation is allowed.
        if (ActiveTargetId != NoTarget)
        {
            var target = ActiveTarget;
            if (!target || target!.Data == null || target.Data.Disconnected || target.HasDied() ||
                !target.GetModifierComponent().HasModifier<ManipulatedModifier>(checkInactive: true,
                    x => x.ManipulatorId == Player.PlayerId))
            {
                ActiveTargetId = NoTarget;
            }
        }

        if (!Player.AmOwner || Player.HasDied() || MeetingHud.Instance ||
            (!HudManager.Instance.UseButton.isActiveAndEnabled && !HudManager.Instance.PetButton.isActiveAndEnabled))
        {
            return;
        }

        HudManager.Instance.KillButton.ToggleVisible(
            ManipulationsDone >= (int)OptionGroupSingleton<ManipulatorOptions>.Instance.KillsUnlockAfter ||
            MiscUtils.ImpAliveCount == 1);
    }

    public static bool CanBeManipulated(PlayerControl? target)
    {
        // Mira queues new modifiers until FixedUpdate. A second cast in the same tick must see it too.
        return target && target!.Data && !target.HasDied() && !target.Data.Disconnected &&
               !target.IsImpostorAligned() && !target.GetModifierComponent().HasModifier<ManipulatedModifier>(checkInactive: true);
    }

    [MethodRpc((uint)TownOfUsRpc.ManipulatorManipulate)]
    public static void RpcManipulate(PlayerControl manipulator, PlayerControl target)
    {
        if (LobbyBehaviour.Instance || manipulator.Data.Role is not ManipulatorRole role ||
            role.ActiveTargetId != NoTarget || manipulator.HasDied() || !CanBeManipulated(target))
        {
            MiscUtils.RunAnticheatWarning(manipulator);
            return;
        }

        target.AddModifier<ManipulatedModifier>(manipulator.PlayerId);
        role.ActiveTargetId = target.PlayerId;
        role.ManipulationsDone++;

        if (manipulator.AmOwner)
        {
            TouAudio.PlaySound(LilWindAssets.ManipulatorManipulateSound);
        }
    }
}
