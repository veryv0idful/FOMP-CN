

using HarmonyLib;

namespace CustomNight.Patch;

using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

[HarmonyPatch(typeof(GlobalCameraSystem), nameof(GlobalCameraSystem.ManageFreddyMusicWind))]
public static class GlobalCameraSystem_ManageFreddyMusicWind_Patch
{
    [HarmonyPrefix]
    public static bool Prefix(GlobalCameraSystem __instance)
    {
        Il2CppSystem.Collections.Generic.List<PlayerBehaviour> windingPlayers = __instance.GetPlayersWindingFreddy();
        if (!CustomNightManager.IsPlayingAsHost) return true;
        if (windingPlayers == null)
        {
            return false;
        }

        float deltaTime = Time.deltaTime;
        float currentWind = __instance.server_FreddyWind;
        int windingCount = windingPlayers.Count;

        if (windingCount > 0)
        {
            __instance.server_FreddyWind = currentWind + deltaTime * windingCount * GlobalCameraSystem.Instance.IndividualFreddyWindRate;
            AnimatronicManager.Instance.freddy.hasBeenWoundAtLeastOnce.Value = true;
        }
        else
        {
            __instance.server_FreddyWind = currentWind - deltaTime * GlobalCameraSystem.Instance.IndividualFreddyUnwindRate;
        }

        __instance.server_FreddyWind = Mathf.Clamp01(__instance.server_FreddyWind);

        __instance.freddyWindUpdate += deltaTime;
        if (__instance.freddyWindUpdate > 0.1f)
        {
            byte windByte = (byte)Mathf.Clamp(Mathf.RoundToInt(__instance.server_FreddyWind * 255f), 0, 255);
            __instance.freddyMusicWindByte.Value = windByte;
            __instance.freddyWindUpdate = 0f;
        }

        return false;
    }
}


[HarmonyPatch(typeof(GlobalCameraSystem), nameof(GlobalCameraSystem.IndividualFreddyWindRate),MethodType.Getter)]
public static class IndividualFreddyWindRatePatch{
 [HarmonyPrefix]
 static bool Prefix(ref float __result)
 {
  __result = CustomNightManager.NightSettings.WindRate;
  return false;
 }
}
[HarmonyPatch(typeof(GlobalCameraSystem), nameof(GlobalCameraSystem.IndividualFreddyUnwindRate),MethodType.Getter)]
public static class IndividualFreddyUnWindRatePatch{
 [HarmonyPrefix]
 static bool Prefix(ref float __result)
 {
  __result = CustomNightManager.NightSettings.UnWindRate;
  return false;
 }
}