using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using Reactor.Networking.Attributes;
using TownOfUs.Modules;
using TownOfUs.Modules.Components;
using TownOfUs.Options.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Roles.Crewmate;

public sealed class AlertRole(IntPtr cppPtr) : CrewmateRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    public override bool IsAffectedByComms => false;
    public DoomableType DoomHintType => DoomableType.Insight;
    public string IdPart => "Alert";

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    public Color RoleColor => TownOfUsColors.Alert;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;
    public RoleAlignment RoleAlignment => RoleAlignment.CrewmateSupport;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.AlertIcon, "TouMira.Role.Crewmate.Alert", 1.45f),
        Icon = LilWindAssets.AlertIcon,
        OptionsScreenshot = TouBanners.CrewmateRoleBanner,
        IntroSound = LilWindAssets.AlertIntroSound
    };

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities { get; } =
    [
        new(MiraLocaleManager.Get("TownOfUsMira.Role.AlertSend", "Announce"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
            MiraLocaleManager.Get("TownOfUsMira.Role.AlertSend.WikiDescription"),
            LilWindAssets.AlertSendButton)
    ];

    /// <summary>
    /// Keeps only what may be shown to everyone: no text tags (a backslash can hide them), no line breaks and not too long.
    /// </summary>
    public static string CleanMessage(string message)
    {
        var limit = (int)OptionGroupSingleton<AlertOptions>.Instance.MaxCharacters;
        var text = new string(message.Where(x => !char.IsControl(x) && x is not ('<' or '>' or '\\')).ToArray());
        if (text.Length <= limit)
        {
            return text;
        }

        // Emojis take two characters, half of one cannot be shown.
        return text[..(char.IsHighSurrogate(text[limit - 1]) ? limit - 1 : limit)];
    }

    [MethodRpc((uint)TownOfUsRpc.SendAlert)]
    public static void RpcSendAlert(PlayerControl sender, string message)
    {
        // An Alert killed while the message was on its way still sent it alive.
        if (sender.Data.Role is not AlertRole && !(sender.HasDied() && sender.GetRoleWhenAlive() is AlertRole))
        {
            MiscUtils.RunAnticheatWarning(sender);
            return;
        }

        var text = CleanMessage(message).Trim();
        if (text.Length > 0)
        {
            AlertBanner.Show(text);
        }
    }
}
