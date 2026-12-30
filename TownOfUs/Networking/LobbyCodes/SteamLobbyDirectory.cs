using Steamworks;

namespace TownOfUs.Networking.LobbyCodes;

internal enum LookupStatus
{
    Missing,
    Found,
    Conflict,
    Unavailable
}

internal static class SteamLobbyDirectory
{
    private const string IndexKey = "lilwind_meu_v1";
    private const string GameKey = "lilwind_room_v1";

    internal static void Find(LobbyAlias alias, Action<LookupStatus, int> complete, ulong expectedListing = 0)
    {
        SteamLobbyCall.Start(false, () =>
        {
            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
            SteamMatchmaking.AddRequestLobbyListStringFilter(IndexKey, alias.Token, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListResultCountFilter(2);
            return SteamMatchmaking.RequestLobbyList();
        }, count =>
        {
            var status = ReadResult(count, alias, expectedListing, out var gameId);
            complete(status, gameId);
        });
    }

    private static LookupStatus ReadResult(ulong? count, LobbyAlias alias, ulong expectedListing, out int gameId)
    {
        gameId = 0;
        if (count == null) return LookupStatus.Unavailable;
        if (count == 0) return LookupStatus.Missing;
        // Two hosts may have checked availability simultaneously. Never pick an arbitrary room.
        if (count > 1) return LookupStatus.Conflict;
        try
        {
            var lobby = SteamMatchmaking.GetLobbyByIndex(0);
            if (expectedListing != 0 && lobby.m_SteamID != 0 && lobby.m_SteamID != expectedListing)
                return LookupStatus.Conflict;
            if (lobby.m_SteamID != 0 && SteamMatchmaking.GetLobbyData(lobby, IndexKey) == alias.Token &&
                alias.TryOpen(lobby.m_SteamID, SteamMatchmaking.GetLobbyData(lobby, GameKey), out gameId))
            {
                return LookupStatus.Found;
            }
        }
        catch (Exception ex)
        {
            Warning($"[LobbyCode] Reading Steam lobby failed: {ex.GetType().Name}");
        }

        return LookupStatus.Unavailable;
    }

    // Only the host stays in this Steam lobby. Players join the actual room via the game.
    internal static void Create(Action<ulong> complete) =>
        SteamLobbyCall.Start(true, () => SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeInvisible, 16),
            id => complete(id ?? 0));

    internal static bool Publish(ulong id, LobbyAlias alias, int gameId)
    {
        try
        {
            var lobby = new CSteamID(id);
            return SteamMatchmaking.SetLobbyData(lobby, GameKey, alias.Seal(id, gameId)) &&
                   SteamMatchmaking.SetLobbyData(lobby, IndexKey, alias.Token);
        }
        catch (Exception ex)
        {
            Warning($"[LobbyCode] Publishing failed: {ex.GetType().Name}");
            return false;
        }
    }

    internal static void Leave(ulong id)
    {
        if (id == 0) return;
        try
        {
            var lobby = new CSteamID(id);
            try
            {
                SteamMatchmaking.SetLobbyJoinable(lobby, false);
                SteamMatchmaking.DeleteLobbyData(lobby, IndexKey);
                SteamMatchmaking.DeleteLobbyData(lobby, GameKey);
            }
            finally
            {
                SteamMatchmaking.LeaveLobby(lobby);
            }
        }
        catch (Exception ex)
        {
            Warning($"[LobbyCode] Leaving Steam lobby failed: {ex.GetType().Name}");
        }
    }
}
