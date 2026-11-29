namespace CustomNight.Patch;
using HarmonyLib;

[HarmonyPatch(typeof(Maintenance._RandomlyDisableSystems_d__47), nameof(Maintenance._RandomlyDisableSystems_d__47.MoveNext))]
public static class Maintenance_RandomlyDisableSystems_Patch
{
    [HarmonyPostfix]
    public static void Postfix(Maintenance._RandomlyDisableSystems_d__47 __instance, ref bool __result)
    {
        if (!__result || __instance == null || !CustomNightManager.IsPlayingAsHost)
        {
            return;
        }

        if (__instance.__1__state == 2 && __instance.__2__current?.TryCast<WaitForSeconds>() != null)
        {
            int ai = CustomNightManager.NightSettings.GetAi(AnimatronicID.Maintenance);
            if (ai == -1)
            {
                return;
            }

            Maintenance maintenance = __instance.__4__this;
            if (maintenance != null)
            {
                maintenance.currentDifficulty = ai;

                if (maintenance.currentDifficulty != 0)
                {
                    float unclampedFactor = ai / 20f;
                    float waitInterval = unclampedFactor * -30f + 60f;
                    __instance.__2__current = new WaitForSeconds(waitInterval);
                }
                else
                {
                    __instance.__1__state = -1;
                    __instance.__2__current = null;
                    __result = false;
                }
            }
        }
    }
}