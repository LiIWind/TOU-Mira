using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Utilities;
using TownOfUs.Modules.DraftMode;
using TownOfUs.Options;
using TownOfUs.Roles.Other;
using UnityEngine;

namespace TownOfUs.Patches.DraftMode
{
    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.BeginGame))]
    public static class GameStartPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(GameStartManager __instance, out bool __state)
        {
            __state = true;

            if (!AmongUsClient.Instance.AmHost)
            {
                MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Info, "[GameStartPatch] Not host, allowing normal start");
                return true;
            }

            if (DraftManager.IsDraftActive)
            {
                MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Warning, "[GameStartPatch] Draft already active, blocking start");
                __state = false;
                return false;
            }
            var roleOpts = OptionGroupSingleton<RoleOptions>.Instance;
            if (roleOpts == null)
            {
                MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Warning, "[GameStartPatch] RoleOptions not found");
                return true;
            }

            var distrib = roleOpts.CurrentRoleDistribution();
            if (distrib is not RoleDistribution.Draft)
            {
                MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Info, $"[GameStartPatch] Not draft mode (distribution: {distrib}), allowing normal start");
                return true;
            }

            // The draft is over and its countdown is running. A new draft must not start on top of it.
            if (DraftApplier.PendingDraftStates.Count > 0 || __instance.startState is not GameStartManager.StartingStates.NotStarting)
            {
                __state = false;
                return false;
            }

            MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Info, "[GameStartPatch] DRAFT MODE DETECTED - Starting draft");

            var players = PlayerControl.AllPlayerControls.Where(p => p != null && p.Data != null && !p.Data.Disconnected && !SpectatorRole.TrackedSpectators.Contains(p.GetBestPlayerDenomination()))
                .ToList();

            if (players.Count == 0)
            {
                MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Error, "[GameStartPatch] No players found, aborting draft");
                return true;
            }
            __state = false;
            if (!DraftEngine.Start(players))
            {
                var message = MiraLocaleManager.Get("TouDraftNotEnoughRolesNotif",
                        "There are not enough enabled roles to draft for <players> players. Enable more roles or change the draft limits.")
                    .Replace("<players>", players.Count.ToString(TownOfUsPlugin.Culture));
                Helpers.CreateAndShowNotification($"<b>{message}</b>", Color.red, new Vector3(0f, 1f, -20f), spr: TouAssets.IconDraftMode)
                    .AdjustNotification();
            }

            return false;
        }

        [HarmonyPostfix]
        public static void Postfix(GameStartManager __instance, bool __state)
        {
            if (!__state)
            {
                return;
            }

            DraftScreenController.Hide();
            DraftStatusOverlay.SetState(OverlayState.Hidden);
            DraftCancelButton.Hide();

        }
    }

    [HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.CoBegin))]
    public static class DraftIntroCutsceneBeginPatch
    {
        [HarmonyPrefix]
        public static void Prefix()
        {
            DraftScreenController.Hide();
            DraftStatusOverlay.SetState(OverlayState.Hidden);
            DraftCancelButton.Hide();
        }
    }

    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static class DraftShipStatusStartPatch
    {
        [HarmonyPostfix]
        public static void Postfix()
        {
            DraftScreenController.Hide();
            DraftStatusOverlay.SetState(OverlayState.Hidden);
            DraftCancelButton.Hide();
        }
    }
}