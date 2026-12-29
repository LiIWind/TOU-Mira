using System.Collections;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using Reactor.Utilities;
using Steamworks;
using UnityEngine;

namespace TownOfUs.Networking.LobbyCodes;

// Use the game's dispatcher. Polling SteamUtils would race SteamManager.Update,
// and the game's AOT build need not contain CallResult<T> for either lobby callback.
public sealed class SteamLobbyCall : CallResult
{
    private static bool _registered;
    private bool _creating;
    private bool _done;
    private bool _expired;
    private ulong? _result;
    private SteamAPICall_t _call;

    public SteamLobbyCall(IntPtr cppPtr) : base(cppPtr) { }

    private SteamLobbyCall() : base(ClassInjector.DerivedConstructorPointer<SteamLobbyCall>())
    {
        ClassInjector.DerivedConstructorBody(this);
    }

    internal static void Start(bool creating, Func<SteamAPICall_t> request, Action<ulong?> complete)
    {
        try
        {
            if (SteamManager.Initialized && CallbackDispatcher.IsInitialized && SteamUser.BLoggedOn())
            {
                if (!_registered)
                {
                    ClassInjector.RegisterTypeInIl2Cpp<SteamLobbyCall>();
                    _registered = true;
                }

                var handler = new SteamLobbyCall { _creating = creating, _call = request() };
                if (handler._call.m_SteamAPICall != 0)
                {
                    CallbackDispatcher.Register(handler._call, handler);
                    Coroutines.Start(Wait(handler, complete));
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            Warning($"[LobbyCode] Steam request failed: {ex.GetType().Name}");
        }

        complete(null);
    }

    private static IEnumerator Wait(SteamLobbyCall handler, Action<ulong?> complete)
    {
        var deadline = Time.realtimeSinceStartup + 25f;
        while (!handler._done && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        if (!handler._done)
        {
            // A late creation still needs its callback so we can release the Steam lobby.
            handler._expired = true;
            try
            {
                if (!handler._creating && CallbackDispatcher.IsInitialized)
                {
                    CallbackDispatcher.Unregister(handler._call, handler);
                }
            }
            catch (Exception ex)
            {
                Warning($"[LobbyCode] Cancelling lookup failed: {ex.GetType().Name}");
            }
        }

        complete(handler._result);
    }

    public override Il2CppSystem.Type GetCallbackType() =>
        _creating ? Il2CppType.Of<LobbyCreated_t>() : Il2CppType.Of<LobbyMatchList_t>();

    public override void OnRunCallResult(IntPtr pvParam, bool bFailed, ulong hSteamAPICall)
    {
        _done = true;
        if (bFailed || pvParam == IntPtr.Zero || hSteamAPICall != _call.m_SteamAPICall) return;
        if (_creating)
        {
            var result = Marshal.PtrToStructure<LobbyCreated_t>(pvParam);
            if (result.m_eResult == EResult.k_EResultOK && result.m_ulSteamIDLobby != 0)
            {
                if (_expired) SteamLobbyDirectory.Leave(result.m_ulSteamIDLobby);
                else _result = result.m_ulSteamIDLobby;
            }
        }
        else
        {
            _result = Marshal.PtrToStructure<LobbyMatchList_t>(pvParam).m_nLobbiesMatching;
        }
    }

    public override void SetUnregistered() => _done = true;
}
