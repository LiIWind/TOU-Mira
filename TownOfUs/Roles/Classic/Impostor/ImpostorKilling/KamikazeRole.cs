using System.Collections;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Networking;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using Reactor.Utilities.Extensions;
using TownOfUs.Networking;
using TownOfUs.Options.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Roles.Impostor;

public sealed class KamikazeRole(IntPtr cppPtr)
    : ImpostorRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    public DoomableType DoomHintType => DoomableType.Relentless;
    public string IdPart => "Kamikaze";

    public string GetAdvancedDescription()
    {
        return
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
            MiscUtils.AppendOptionsText(GetType());
    }

    public Color RoleColor => TownOfUsColors.Impostor;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;
    public RoleAlignment RoleAlignment => RoleAlignment.ImpostorKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.KamikazeIcon, "TouMira.Role.Impostor.Kamikaze", 1.45f),
        Icon = LilWindAssets.KamikazeIcon,
        IntroSound = LilWindAssets.KamikazeIntroSound,
        OptionsScreenshot = TouBanners.ImpostorRoleBanner,
        CanUseVent = OptionGroupSingleton<KamikazeOptions>.Instance.CanVent
    };

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities
    {
        get
        {
            return
            [
                new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Detonate", "Detonate"),
                    MiraLocaleManager.Get("MiraApi.AbilityType.Radius"),
                    MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Detonate.WikiDescription").Replace("<maxKills>",
                        $"{(int)OptionGroupSingleton<KamikazeOptions>.Instance.MaxKills}"),
                    LilWindAssets.KamikazeDetonateButton)
            ];
        }
    }

    public static float BlastRadius => OptionGroupSingleton<KamikazeOptions>.Instance.DetonateRadius *
                                       ShipStatus.Instance.MaxLightRadius;

    /// <summary>
    /// Runs on the Kamikaze's client. Others are killed first, while the Kamikaze is still alive to be the killer.
    /// </summary>
    public static void Detonate(PlayerControl kamikaze)
    {
        if (!ShipStatus.Instance || MeetingHud.Instance || ExileController.Instance || kamikaze.HasDied())
        {
            return;
        }

        var position = kamikaze.GetTruePosition();
        var victims = Helpers.GetClosestPlayers(kamikaze, BlastRadius)
            .Where(x => x && x.Data && !x.HasDied() && !x.Data.Disconnected)
            .ToList();
        victims.Shuffle();

        var maxKills = (int)OptionGroupSingleton<KamikazeOptions>.Instance.MaxKills;
        while (victims.Count > maxKills)
        {
            victims.RemoveAt(victims.Count - 1);
        }

        RpcKamikazeBlast(kamikaze, position);

        if (victims.Count > 0)
        {
            kamikaze.RpcSpecialMultiMurder(victims, MeetingCheck.OutsideMeeting, true, teleportMurderer: false,
                causeOfDeath: "KamikazeBlast");
        }

        // The Kamikaze always goes down with the blast, even with a shield on.
        kamikaze.RpcSpecialMultiMurder([kamikaze], MeetingCheck.OutsideMeeting, true, ignoreShields: true,
            resetKillTimer: false, teleportMurderer: false, showKillAnim: false, causeOfDeath: "KamikazeBlast");
    }

    [MethodRpc((uint)TownOfUsRpc.KamikazeBlast)]
    public static void RpcKamikazeBlast(PlayerControl kamikaze, Vector2 position)
    {
        if (LobbyBehaviour.Instance || kamikaze.Data.Role is not KamikazeRole)
        {
            MiscUtils.RunAnticheatWarning(kamikaze);
            return;
        }

        if (!ShipStatus.Instance || !PlayerControl.LocalPlayer)
        {
            return;
        }

        // Only players close enough to see it get the flash and the sound.
        var heard = kamikaze.AmOwner ||
                    Vector2.Distance(PlayerControl.LocalPlayer.GetTruePosition(), position) <=
                    ShipStatus.Instance.MaxLightRadius * 1.5f;
        if (!heard)
        {
            return;
        }

        TouAudio.PlaySound(TouAudio.BombExplode);
        HudManager.Instance.StartCoroutine(HudManager.Instance.PlayerCam.CoShakeScreen(0.4f, 1.5f));
        Coroutines.Start(CoShowBlast(position));
    }

    private static IEnumerator CoShowBlast(Vector2 position)
    {
        var sphere = MiscUtils.CreateSpherePrimitive(new Vector3(position.x, position.y, position.y / 1000f + 0.001f),
            OptionGroupSingleton<KamikazeOptions>.Instance.DetonateRadius);
        yield return new WaitForSeconds(0.6f);
        if (sphere)
        {
            sphere.Destroy();
        }
    }
}
