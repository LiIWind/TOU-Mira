using System.Globalization;
using System.Text;
using BepInEx;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using UnityEngine;

namespace TownOfUs.Modules;

/// <summary>
/// Second names shown next to the names of chosen players, only in meetings. They come from a text file of the host.
/// </summary>
public static class MeetingNicknames
{
    private const int MaxLength = 25;

    private const string DefaultColor = "#C8C8C8";

    // Always there, also without the file. A line of the host's file for the same player replaces it.
    private static readonly string[] BuiltIn =
    [
        "MACZETA = Kocham LGBT | rainbow"
    ];
    private const string Rainbow = "rainbow";

    private static readonly Dictionary<byte, (string Text, string Color)> Nicknames = [];

    // Unity knows the English names and the codes.
    private static readonly Dictionary<string, string> PolishColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["czerwony"] = "#FF3030",
        ["zielony"] = "#30D030",
        ["niebieski"] = "#4080FF",
        ["błękitny"] = "#40E0FF",
        ["żółty"] = "#FFE030",
        ["pomarańczowy"] = "#FF9020",
        ["różowy"] = "#FF70C0",
        ["fioletowy"] = "#A050FF",
        ["złoty"] = "#F0C040",
        ["brązowy"] = "#A06030",
        ["biały"] = "#FFFFFF",
        ["czarny"] = "#000000",
        ["szary"] = "#909090",
        ["tęcza"] = Rainbow,
        ["tęczowy"] = Rainbow
    };

    private static string FilePath => Path.Combine(Paths.ConfigPath, "MeetingNicknames.txt");

    public static void CreateFile()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                File.WriteAllText(FilePath,
                    "# Drugie nicki na spotkaniach. Liczy sie tylko plik hosta, zmiany dzialaja od nastepnego spotkania.\n" +
                    "# Second names in meetings. Only the host's file counts, changes apply from the next meeting.\n" +
                    "# Nick = Drugi nick | kolor\n" +
                    "# Kolor / color: czerwony, red, #FF8800, rainbow\n");
            }
        }
        catch (Exception e)
        {
            Error($"Could not create {FilePath}: {e.Message}");
        }
    }

    public static string GetSuffix(byte playerId)
    {
        if (!Nicknames.TryGetValue(playerId, out var nickname))
        {
            return string.Empty;
        }

        var text = $"({nickname.Text})";
        return $" <size=75%>{(nickname.Color == Rainbow ? GetRainbowText(text) : $"<color={nickname.Color}>{text}</color>")}</size>";
    }

    private static string GetRainbowText(string text)
    {
        // Moves in steps, because every new text rebuilds the mesh of the name.
        var offset = Mathf.Floor(Time.time * 15f) * 0.03f;
        var result = new StringBuilder();
        var letters = StringInfo.GetTextElementEnumerator(text);
        while (letters.MoveNext())
        {
            var color = Color.HSVToRGB(Mathf.Repeat(letters.ElementIndex * 0.07f - offset, 1f), 0.75f, 1f);
            result.Append(CultureInfo.InvariantCulture, $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{letters.GetTextElement()}</color>");
        }

        return result.ToString();
    }

    /// <summary>
    /// Forgets the names of the last game. Player ids are reused, and the host's names only arrive after a meeting starts.
    /// </summary>
    [RegisterEvent]
    public static void RoundStartEventHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro)
        {
            Nicknames.Clear();
        }
    }

    [RegisterEvent]
    public static void StartMeetingEventHandler(StartMeetingEvent _)
    {
        if (!PlayerControl.LocalPlayer.IsHost())
        {
            return;
        }

        var fromFile = ReadFile();
        var lines = new List<string>();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player && player.Data && fromFile.TryGetValue(player.Data.PlayerName.Trim(), out var nickname))
            {
                lines.Add($"{player.PlayerId}={nickname.Color}={nickname.Text}");
            }
        }

        // Also sent when empty, to remove the names of the last meeting.
        RpcSetNicknames(PlayerControl.LocalPlayer, string.Join('\n', lines));
    }

    [MethodRpc((uint)TownOfUsRpc.SetMeetingNicknames)]
    public static void RpcSetNicknames(PlayerControl host, string nicknames)
    {
        if (!host.IsHost())
        {
            MiscUtils.RunAnticheatWarning(host);
            return;
        }

        Nicknames.Clear();
        foreach (var line in nicknames.Split('\n'))
        {
            var parts = line.Split('=', 3);
            if (parts.Length == 3 && byte.TryParse(parts[0], out var playerId))
            {
                Nicknames[playerId] = (Clean(parts[2]), ParseColor(parts[1]));
            }
        }
    }

    private static Dictionary<string, (string Text, string Color)> ReadFile()
    {
        var result = new Dictionary<string, (string Text, string Color)>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var line in BuiltIn.Concat(File.Exists(FilePath) ? File.ReadAllLines(FilePath) : []))
            {
                var parts = line.Split('=', 2);
                if (line.StartsWith('#') || parts.Length != 2)
                {
                    continue;
                }

                var value = parts[1].Split('|', 2);
                var nickname = Clean(value[0]);
                if (nickname.Length > 0)
                {
                    result[parts[0].Trim()] = (nickname, value.Length == 2 ? ParseColor(value[1].Trim()) : DefaultColor);
                }
            }
        }
        catch (Exception e)
        {
            Error($"Could not read {FilePath}: {e.Message}");
        }

        return result;
    }

    private static string ParseColor(string text)
    {
        text = PolishColors.GetValueOrDefault(text, text);
        if (text.Equals(Rainbow, StringComparison.OrdinalIgnoreCase))
        {
            return Rainbow;
        }

        if (ColorUtility.TryParseHtmlString(text, out var color))
        {
            return "#" + ColorUtility.ToHtmlStringRGB(color);
        }

        Warning($"Unknown color of a meeting nickname: {text}");
        return DefaultColor;
    }

    // No text tags, also not the ones hidden behind a backslash.
    private static string Clean(string nickname)
    {
        var text = new string(nickname.Where(x => !char.IsControl(x) && x is not ('<' or '>' or '\\')).ToArray()).Trim();
        return text.Length > MaxLength ? text[..MaxLength] : text;
    }
}
