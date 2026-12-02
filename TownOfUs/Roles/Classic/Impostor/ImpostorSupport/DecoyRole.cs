using System.Collections;
using HarmonyLib;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using Reactor.Utilities.Extensions;
using TownOfUs.Buttons.Impostor;
using TownOfUs.Modifiers.Game.Universal;
using TownOfUs.Modules.Components;
using TownOfUs.Options.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Roles.Impostor;

public sealed class DecoyRole(IntPtr cppPtr) : ImpostorRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    // Planted bodies by the id of the player who planted them, filled on every client. Kept outside the role instance:
    // the role is deinitialized when the Decoy dies, and a body vanishing at that moment would give itself away.
    private static readonly Dictionary<byte, DeadBody> ActiveDecoys = [];

    public DoomableType DoomHintType => DoomableType.Trickster;
    public string IdPart => "Decoy";

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    public Color RoleColor => TownOfUsColors.Decoy;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;
    public RoleAlignment RoleAlignment => RoleAlignment.ImpostorSupport;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(TouRoleIcons.Undertaker, "TouMira.Role.Impostor.Decoy", 1.45f),
        UseVanillaKillButton = true,
        Icon = TouRoleIcons.Undertaker,
        OptionsScreenshot = TouBanners.ImpostorRoleBanner,
        IntroSound = TouAudio.ImpostorIntroSound
    };

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities { get; } =
    [
        new(MiraLocaleManager.Get("TownOfUsMira.Role.DecoySample", "Sample"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Interaction"),
            MiraLocaleManager.Get("TownOfUsMira.Role.DecoySample.WikiDescription"),
            TouImpAssets.SampleSprite),
        new(MiraLocaleManager.Get("TownOfUsMira.Role.DecoyPlant", "Plant"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
            MiraLocaleManager.Get("TownOfUsMira.Role.DecoyPlant.WikiDescription"),
            TouImpAssets.PlaceSprite)
    ];

    public void LobbyStart()
    {
        ClearSample();
        RemoveAllDecoys();
    }

    public override void OnVotingComplete()
    {
        RoleBehaviourStubs.OnVotingComplete(this);

        if (Player.AmOwner)
        {
            ClearSample();
        }
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);

        if (targetPlayer.AmOwner)
        {
            ClearSample();
        }
    }

    private static void ClearSample()
    {
        CustomButtonSingleton<DecoySampleButton>.Instance.SampledId = null;
    }

    public static bool HasActiveDecoy(byte ownerId)
    {
        return ActiveDecoys.TryGetValue(ownerId, out var body) && body;
    }

    /// <summary>
    /// Only a living, connected player can be imitated.
    /// </summary>
    public static bool CanImitate(byte playerId)
    {
        var data = GameData.Instance ? GameData.Instance.GetPlayerById(playerId) : null;
        return data != null && !data.Disconnected && !data.IsDead && data.Object;
    }

    [MethodRpc((uint)TownOfUsRpc.PlantDecoy)]
    public static void RpcPlantDecoy(PlayerControl decoy, byte appearanceOf, Vector2 position)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(decoy);
            return;
        }

        if (decoy.Data.Role is not DecoyRole)
        {
            Error("RpcPlantDecoy - Invalid Decoy");
            return;
        }

        // The victim may have died or a meeting may have started while the RPC was on its way.
        if (MeetingHud.Instance || ExileController.Instance || !CanImitate(appearanceOf))
        {
            return;
        }

        RemoveDecoy(decoy.PlayerId);

        var player = GameData.Instance.GetPlayerById(appearanceOf).Object;
        var options = OptionGroupSingleton<DecoyOptions>.Instance;

        // Same steps as a real kill, minus everything that touches the victim: no Die(), no murder events.
        var body = Instantiate(GameManager.Instance.deadBodyPrefab[0]);
        body.gameObject.AddComponent<FakeBodyMarker>();
        body.ParentId = appearanceOf;

        var colorId = player.Data.DefaultOutfit.ColorId;
        body.bodyRenderers.Do(x => PlayerMaterial.SetColors(colorId, x));
        PlayerMaterial.SetColors(colorId, body.bloodSplatter);

        var bodyPosition = (Vector3)position + decoy.KillAnimations[0].BodyOffset;
        bodyPosition.z = bodyPosition.y / 1000f;
        body.transform.position = bodyPosition;

        // Real bodies are scaled like this in TownOfUsEventHandlers.
        if (player.HasModifier<MiniModifier>())
        {
            body.transform.localScale *= 0.7f;
        }

        if (player.HasModifier<GiantModifier>())
        {
            body.transform.localScale /= 0.7f;
        }

        if (PlayerControl.LocalPlayer.IsImpostorAligned())
        {
            if (options.ImpostorsSeeDecoyAsFake)
            {
                foreach (var rend in body.bodyRenderers)
                {
                    rend.color = rend.color.SetAlpha(0.6f);
                    rend.SetOutline(TownOfUsColors.Decoy);
                }
            }

            // The game skips bodies already marked as reported: the report button does not light up for this one,
            // and a real body lying next to it can still be reported.
            body.Reported = !options.DecoyCanBeReportedByImpostors;
        }

        ActiveDecoys[decoy.PlayerId] = body;
        Coroutines.Start(CoWatchDecoy(body, decoy.PlayerId, appearanceOf, options.DecoyLifetime));
    }

    [MethodRpc((uint)TownOfUsRpc.RemoveDecoy)]
    public static void RpcRemoveDecoy(PlayerControl decoy)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(decoy);
            return;
        }

        // No role check: the planter may have died or changed roles since. Only their own decoy is affected.
        RemoveDecoy(decoy.PlayerId);
    }

    /// <summary>
    /// Removes the decoy planted by the given player on this client.
    /// </summary>
    public static void RemoveDecoy(byte ownerId)
    {
        if (!ActiveDecoys.Remove(ownerId, out var body) || !body)
        {
            return;
        }

        // Destroy only takes effect at the end of the frame, so hide it from object searches right away.
        body.gameObject.SetActive(false);
        Destroy(body.gameObject);
    }

    public static void RemoveAllDecoys()
    {
        ActiveDecoys.Keys.ToList().ForEach(RemoveDecoy);
    }

    /// <summary>
    /// Removes every decoy that looks like the given player.
    /// </summary>
    public static void RemoveDecoysImitating(byte playerId)
    {
        ActiveDecoys.Where(x => x.Value && x.Value.ParentId == playerId).Select(x => x.Key).ToList().ForEach(RemoveDecoy);
    }

    /// <summary>
    /// The vanilla meeting intro shows everyone whose body is on the map as dead. Leaves only the decoy that was actually
    /// reported (once), so the intro looks exactly like the one of a real report.
    /// </summary>
    public static void RemoveUnreportedDecoys(byte? reportedId)
    {
        var kept = false;
        foreach (var (ownerId, body) in ActiveDecoys.ToList())
        {
            if (!kept && body && body.ParentId == reportedId)
            {
                kept = true;
                continue;
            }

            RemoveDecoy(ownerId);
        }
    }

    private static IEnumerator CoWatchDecoy(DeadBody body, byte ownerId, byte appearanceOf, float lifetime)
    {
        var elapsed = 0f;
        var expired = false;

        while (true)
        {
            yield return null;

            if (!body || !ActiveDecoys.TryGetValue(ownerId, out var active) || active != body)
            {
                yield break;
            }

            // The meeting flow removes the decoy itself and still needs it for the intro.
            if (MeetingHud.Instance)
            {
                continue;
            }

            // Safety net for deaths and disconnects that raise no event.
            if (!CanImitate(appearanceOf))
            {
                RemoveDecoy(ownerId);
                yield break;
            }

            if (lifetime <= 0f)
            {
                continue;
            }

            elapsed += Time.deltaTime;
            if (elapsed < lifetime)
            {
                continue;
            }

            if (!expired && PlayerControl.LocalPlayer && PlayerControl.LocalPlayer.PlayerId == ownerId)
            {
                expired = true;
                RpcRemoveDecoy(PlayerControl.LocalPlayer);
            }
            else if (elapsed >= lifetime + 2f)
            {
                // The planter left, so nobody will send the RPC.
                RemoveDecoy(ownerId);
            }
        }
    }
}
