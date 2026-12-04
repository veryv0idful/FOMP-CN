using HarmonyLib;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Internal;

namespace CustomNight.Patch;

[HarmonyPatch(typeof(WrappedLobbyService), nameof(WrappedLobbyService.CreateLobbyAsync))]
public static class LobbyNamePatch
{
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    public static void Prefix(ref string lobbyName, ref CreateLobbyOptions options)
    {
        lobbyName = lobbyName.Remove(lobbyName.Length - 8) + " (Custom Night)";
    }
}