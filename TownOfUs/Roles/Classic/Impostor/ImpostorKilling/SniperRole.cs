using System.Collections;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Networking;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using Reactor.Utilities.Extensions;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Networking;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Roles.Impostor;

/// <summary>
/// Aims with the mouse and fires a bullet that crosses the whole map, through walls and players.
/// <see cref="BulletsLeft"/> is kept the same on every client by <see cref="RpcShot"/>.
/// </summary>
public sealed class SniperRole(IntPtr cppPtr) : ImpostorRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    public const float HitRadius = 0.3f;

    public int BulletsLeft { get; set; }

    public DoomableType DoomHintType => DoomableType.Relentless;
    public string IdPart => "Sniper";

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    public Color RoleColor => TownOfUsColors.Impostor;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;
    public RoleAlignment RoleAlignment => RoleAlignment.ImpostorKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.SniperIcon, "TouMira.Role.Impostor.Sniper", 1.45f),
        Icon = LilWindAssets.SniperIcon,
        IntroSound = LilWindAssets.SniperIntroSound,
        OptionsScreenshot = TouBanners.ImpostorRoleBanner,
    };

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities =>
    [
        new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Aim", "Aim"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Aim.WikiDescription"),
            LilWindAssets.SniperAimButton),
    ];

    public override void Initialize(PlayerControl player)
    {
        RoleBehaviourStubs.Initialize(this, player);
        BulletsLeft = (int)OptionGroupSingleton<SniperOptions>.Instance.Bullets;
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);
    }

    public void FixedUpdate()
    {
        if (!Player || Player.Data.Role is not SniperRole || Player.HasDied() || !Player.AmOwner ||
            MeetingHud.Instance ||
            (!HudManager.Instance.UseButton.isActiveAndEnabled && !HudManager.Instance.PetButton.isActiveAndEnabled))
        {
            return;
        }

        HudManager.Instance.KillButton.ToggleVisible(!OptionGroupSingleton<SniperOptions>.Instance.KillOnlyWhenEmpty ||
                                                     BulletsLeft <= 0 || MiscUtils.ImpAliveCount == 1);
    }

    /// <summary>Who a shot from <paramref name="origin"/> towards <paramref name="direction"/> kills.</summary>
    public static List<PlayerControl> FindVictims(PlayerControl sniper, Vector2 origin, Vector2 direction)
    {
        return PlayerControl.AllPlayerControls.ToArray().Where(x =>
        {
            if (!x || x == sniper || x.Data == null || x.Data.Disconnected || x.HasDied() || x.inVent ||
                x.IsImpostorAligned() || PelicanRole.IsSwallowed(x) || SchrodingerCatRole.IsAlliedWith(x, sniper))
            {
                return false;
            }

            var point = x.GetTruePosition();
            return SniperGeometry.IsHit(origin.x, origin.y, direction.x, direction.y, point.x, point.y, HitRadius);
        }).ToList();
    }

    /// <summary>Runs on the Sniper's client: tells everyone about the shot, then kills whoever stood in line.</summary>
    public static void Fire(PlayerControl sniper, Vector2 target)
    {
        if (sniper.Data.Role is not SniperRole { BulletsLeft: > 0 } || sniper.HasDied() || MeetingHud.Instance ||
            ExileController.Instance)
        {
            return;
        }

        var origin = sniper.GetTruePosition();
        var direction = target - origin;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = sniper.cosmetics.FlipX ? Vector2.left : Vector2.right;
        }

        var victims = FindVictims(sniper, origin, direction);
        RpcShot(sniper, origin, direction.normalized);

        if (victims.Count > 0)
        {
            sniper.RpcSpecialMultiMurder(victims, MeetingCheck.OutsideMeeting, true, teleportMurderer: false,
                causeOfDeath: "Sniped");
        }
    }

    [MethodRpc((uint)TownOfUsRpc.SniperShot)]
    public static void RpcShot(PlayerControl sniper, Vector2 origin, Vector2 direction)
    {
        if (LobbyBehaviour.Instance || sniper.Data.Role is not SniperRole role || role.BulletsLeft <= 0)
        {
            MiscUtils.RunAnticheatWarning(sniper);
            return;
        }

        // The bullet is spent on every client, even one that already shows the meeting.
        role.BulletsLeft--;

        if (MeetingHud.Instance || ExileController.Instance || !ShipStatus.Instance)
        {
            return;
        }
        var local = PlayerControl.LocalPlayer;

        // Only the impostor side sees where the bullet went.
        if (local && (sniper.AmOwner || local.IsImpostorAligned()))
        {
            Coroutines.Start(CoShowTrail(origin, direction));
        }

        if (local && (sniper.AmOwner || Vector2.Distance(local.GetTruePosition(), origin) <=
                OptionGroupSingleton<SniperOptions>.Instance.SoundRange))
        {
            TouAudio.PlaySound(LilWindAssets.SniperShotSound);
        }
    }

    public static LineRenderer CreateLine(string name, Color color, float width)
    {
        var go = new GameObject(name);
        var line = go.AddComponent<LineRenderer>();
        var shader = Shader.Find("Sprites/Default");
        line.material = shader ? new Material(shader) : HudManager.Instance.FullScreen.material;
        line.positionCount = 2;
        line.startWidth = width;
        line.endWidth = width;
        line.startColor = color;
        line.endColor = color;
        line.useWorldSpace = true;
        return line;
    }

    private static IEnumerator CoShowTrail(Vector2 origin, Vector2 direction)
    {
        var line = CreateLine("SniperTrail", new Color(1f, 0.9f, 0.5f, 0.85f), 0.06f);
        // Same depth as the players, so walls and the shadow hide it like anything else on the map.
        var z = origin.y / 1000f;
        var end = origin + direction.normalized * SniperGeometry.ShotLength;
        line.SetPosition(0, new Vector3(origin.x, origin.y, z));
        line.SetPosition(1, new Vector3(end.x, end.y, z));

        yield return new WaitForSeconds(0.5f);

        if (line)
        {
            line.gameObject.Destroy();
        }
    }
}
