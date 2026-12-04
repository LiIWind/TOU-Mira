using System.Collections;
using HarmonyLib;
using InnerNet;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Utilities;
using Reactor.Utilities;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfUs.Modules;

// Code Review: Should be using a MonoBehaviour
public sealed class Trap : IDisposable
{
    public static readonly List<Trap> _traps = [];

    // Long enough to ignore a teleport through the trap, short enough to catch everyone who walks through.
    private const float MinSecondsInTrap = 0.25f;

    // How far a player has to move from where a meeting put them before the trap counts them again.
    private const float MovedAwayDistance = 0.1f;

    // A bigger jump is a spawn choice (Airship) or another teleport, not walking.
    private const float TeleportDistance = 1f;

    private readonly Dictionary<byte, float> _secondsInTrap = [];

    // Where each player stood when play resumed after a meeting. Null until the first frame after it.
    private Dictionary<byte, Vector2>? _placedByMeeting;
    private bool _meetingSeen;
    public TrapperRole? _owner;
    public Transform? _transform;
    private static float TrapSize => OptionGroupSingleton<TrapperOptions>.Instance.TrapSize;

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    public IEnumerator FrameTimer()
    {
        while (_transform != null)
        {
            yield return 0;
            Update();
        }
    }

    public void Update()
    {
        if (_transform == null || !_owner ||
            !PlayerControl.LocalPlayer ||
            !PlayerControl.LocalPlayer.Data ||
            PlayerControl.LocalPlayer.Data.Role == null ||
            !ShipStatus.Instance ||
            (AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started && !TutorialManager.InstanceExists))
        {
            return;
        }

        // Being moved to the table for a meeting is not walking through the trap.
        if (MeetingHud.Instance || ExileController.Instance)
        {
            _secondsInTrap.Clear();
            _meetingSeen = true;
            return;
        }

        // Neither is standing where the meeting left a player: they count only once they have walked away from it.
        if (_meetingSeen)
        {
            _meetingSeen = false;
            _placedByMeeting = Helpers.GetAlivePlayers().ToDictionary(x => x.PlayerId, x => x.GetTruePosition());
        }

        foreach (var player in Helpers.GetAlivePlayers())
        {
            if (_placedByMeeting != null && _placedByMeeting.TryGetValue(player.PlayerId, out var placedAt))
            {
                var moved = Vector2.Distance(placedAt, player.GetTruePosition());
                if (moved < MovedAwayDistance || moved > TeleportDistance)
                {
                    _placedByMeeting[player.PlayerId] = player.GetTruePosition();
                    _secondsInTrap.Remove(player.PlayerId);
                    continue;
                }

                _placedByMeeting.Remove(player.PlayerId);
            }

            // PluginSingleton<TownOfUs>.Instance.Log.LogMessage($"player with byte {player.PlayerId} is {Vector2.Distance(transform.position, player.GetTruePosition())} away");
            if (Vector2.Distance(_transform.position, player.GetTruePosition()) <
                (TrapSize + 0.01f) * ShipStatus.Instance.MaxLightRadius && player != _owner!.Player)
            {
                var seconds = _secondsInTrap.GetValueOrDefault(player.PlayerId) + Time.deltaTime;
                _secondsInTrap[player.PlayerId] = seconds;
                if (seconds < MinSecondsInTrap)
                {
                    continue;
                }

                var role = player.Data.Role;

                if (player.TryGetModifierOfType<ICachedRole>(out var cachedMod))
                {
                    role = cachedMod.CachedRole;
                }

                // Everyone counts once, with their latest role.
                _owner.TrappedPlayers[player.PlayerId] = role;
            }
            else
            {
                _secondsInTrap.Remove(player.PlayerId);
            }
        }
    }

    public static void CreateTrap(TrapperRole player, Vector3 location)
    {
        var trapSize = OptionGroupSingleton<TrapperOptions>.Instance.TrapSize * ShipStatus.Instance.MaxLightRadius * 2f;

        var trapPref = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        trapPref.name = "Trap";
        trapPref.transform.localScale = new Vector3(trapSize, trapSize, trapSize);
        Object.Destroy(trapPref.GetComponent<SphereCollider>());
        trapPref.GetComponent<MeshRenderer>().material = AuAvengersAnims.TrapMaterial;
        trapPref.transform.position = location;

        var trap = new Trap
        {
            _owner = player,
            _transform = trapPref.transform
        };

        Coroutines.Start(trap.FrameTimer());

        _traps.Add(trap);
    }

    public static void Clear()
    {
        _traps.Do(x => x.Destroy());
        _traps.Clear();
    }

    public void Destroy()
    {
        Dispose();
    }

    private void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_transform != null && _transform.gameObject != null)
            {
                Object.Destroy(_transform.gameObject);
            }

            Coroutines.Stop(FrameTimer());
        }
    }
}