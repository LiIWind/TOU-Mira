using AmongUs.GameOptions;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Modifiers.Types;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using TownOfUs.Modules;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Options.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Roles.Neutral;

/// <summary>
/// An attack does not kill the Cat but moves it to the attacker's team. The state is changed on every client
/// in the same <see cref="TownOfUs.Events.Neutral.SchrodingerCatEvents"/> handler, so it stays the same everywhere.
/// </summary>
public sealed class SchrodingerCatRole(IntPtr cppPtr)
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
            $"{TownOfUsColors.Neutral.ToTextColor()}{MiraLocaleManager.Get("NeutralBenignTaskHeader")}</color>";
        orCreateTask.name = "NeutralRoleText";
    }

    public int TransformsLeft { get; set; }
    public CatTeam AlliedTeam { get; set; } = CatTeam.None;
    public byte AllyId { get; set; } = SchrodingerCatRules.NoAlly;

    public DoomableType DoomHintType => DoomableType.Trickster;
    public string IdPart => "SchrodingerCat";

    public string RoleName => AlliedTeam switch
    {
        CatTeam.Crew => MiraLocaleManager.Get("TownOfUsMira.Role.SchrodingerCat.Crew"),
        CatTeam.Impostor => MiraLocaleManager.Get("TownOfUsMira.Role.SchrodingerCat.Impostor"),
        CatTeam.Solo => MiraLocaleManager.Get("TownOfUsMira.Role.SchrodingerCat.Solo")
            .Replace("<role>", AllyRole is ICustomRole custom ? custom.RoleName : AllyRole?.NiceName ?? string.Empty),
        _ => MiraLocaleManager.Get("TownOfUsMira.Role.SchrodingerCat"),
    };

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    [HideFromIl2Cpp] public List<AdvancedWikiAbilityDescription> WikiAbilities => [];

    public Color RoleColor => AlliedTeam switch
    {
        CatTeam.Crew => Palette.CrewmateBlue,
        CatTeam.Impostor => TownOfUsColors.Impostor,
        CatTeam.Solo when AllyRole is ICustomRole custom => custom.RoleColor,
        _ => TownOfUsColors.SchrodingerCat,
    };

    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;
    public RoleAlignment RoleAlignment => RoleAlignment.NeutralBenign;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.SchrodingerCatIcon, "TouMira.Role.Neutral.SchrodingerCat",
            1.45f),
        IntroSound = LilWindAssets.SchrodingerCatIntroSound,
        Icon = LilWindAssets.SchrodingerCatIcon,
        OptionsScreenshot = TouBanners.NeutralRoleBanner,
        GhostRole = (RoleTypes)RoleId.Get<NeutralGhostRole>()
    };

    /// <summary>What the Cat looks like to information roles and to the Sheriff: its team.</summary>
    public RoleAlignment ApparentAlignment => AlliedTeam switch
    {
        CatTeam.Crew => RoleAlignment.CrewmateSupport,
        CatTeam.Impostor => RoleAlignment.ImpostorSupport,
        CatTeam.Solo when AllyRole != null => MiscUtils.GetRoleAlignment(AllyRole),
        _ => RoleAlignment.NeutralBenign,
    };

    private PlayerControl? Ally => AllyId == SchrodingerCatRules.NoAlly ? null : MiscUtils.PlayerById(AllyId);

    private RoleBehaviour? AllyRole => Ally ? Ally!.GetRoleWhenAlive() : null;

    public override void Initialize(PlayerControl player)
    {
        RoleBehaviourStubs.Initialize(this, player);
        TransformsLeft = (int)OptionGroupSingleton<SchrodingerCatOptions>.Instance.TransformCount;
        AlliedTeam = CatTeam.None;
        AllyId = SchrodingerCatRules.NoAlly;
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);
    }

    public bool WinConditionMet()
    {
        return false;
    }

    private static readonly HashSet<byte> CheckingWins = [];

    public override bool DidWin(GameOverReason gameOverReason)
    {
        // A Fairy or Mercenary can depend on the very Cat that joined them.
        var id = Player.PlayerId;
        if (!CheckingWins.Add(id))
        {
            return false;
        }

        try
        {
            var teamWon = AlliedTeam is CatTeam.Crew or CatTeam.Impostor &&
                          PlayerControl.AllPlayerControls.ToArray().Any(x =>
                              x && x != Player && x.Data != null && AsCat(x) == null && TeamOf(x) == AlliedTeam &&
                              PlayerWon(x, gameOverReason));
            var ally = Ally;
            var allyWon = ally != null && ally && ally.Data != null && PlayerWon(ally, gameOverReason);

            return SchrodingerCatRules.Wins(AlliedTeam, !Player.HasDied(), teamWon, allyWon);
        }
        finally
        {
            CheckingWins.Remove(id);
        }
    }

    private static bool PlayerWon(PlayerControl player, GameOverReason gameOverReason)
    {
        var role = player.GetRoleWhenAlive();
        return (role != null && role.DidWin(gameOverReason)) ||
               player.HasModifier<GameModifier>(x => x.DidWin(gameOverReason) == true);
    }

    public static CatTeam TeamOf(PlayerControl player)
    {
        return SchrodingerCatRules.TeamOf(player.IsImpostorAligned(), player.IsTrueCrew());
    }

    public static SchrodingerCatRole? AsCat(PlayerControl? player)
    {
        return player && player!.Data && player.Data.Role is SchrodingerCatRole cat ? cat : null;
    }

    /// <summary>Whether <paramref name="other"/> is on the team the Cat currently plays for.</summary>
    public static bool IsAlliedWith(PlayerControl? cat, PlayerControl? other)
    {
        var role = AsCat(cat);
        if (role == null || !other || other == cat)
        {
            return false;
        }

        return SchrodingerCatRules.IsAlly(role.AlliedTeam, role.AllyId, TeamOf(other!), other!.PlayerId);
    }

    /// <summary>
    /// The Cat and its teammates who see each other's roles: every impostor for an impostor Cat, otherwise
    /// only the player who attacked it.
    /// </summary>
    public static bool SeesEachOther(PlayerControl? cat, PlayerControl? other)
    {
        var role = AsCat(cat);
        if (role == null || !other || other == cat)
        {
            return false;
        }

        return role.AlliedTeam switch
        {
            CatTeam.Impostor => other!.IsImpostorAligned(),
            CatTeam.Crew or CatTeam.Solo => other!.PlayerId == role.AllyId,
            _ => false,
        };
    }
}
