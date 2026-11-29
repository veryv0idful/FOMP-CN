namespace CustomNight.Patch;
using HarmonyLib;

[HarmonyPatch(typeof(Maintenance._RandomlyDisableSystems_d__47), nameof(Maintenance._RandomlyDisableSystems_d__47.MoveNext))]
public static class Maintenance_RandomlyDisableSystems_Patch
{
    [HarmonyPostfix]
    public static void Postfix(Maintenance._RandomlyDisableSystems_d__47 __instance, ref bool __result)
    {
        if (!__result || __instance == null)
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
                    float waitInterval = Mathf.Max(1f, unclampedFactor * -30f + 60f);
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


[HarmonyPatch(typeof(KeypadSystem._GameplayLoop_d__23), nameof(KeypadSystem._GameplayLoop_d__23.MoveNext))]
public static class KeypadSystem_GameplayLoop_Patch
{
    [HarmonyPostfix]
    public static void Postfix(KeypadSystem._GameplayLoop_d__23 __instance, ref bool __result)
    {
        if (!__result || __instance == null)
        {
            return;
        }
        if (__instance.__1__state == 2 && __instance.__2__current?.TryCast<WaitForSeconds>() != null)
        {
            int ai = CustomNightManager.NightSettings.GetAi(AnimatronicID.Keypad);
            if (ai == -1)
            {
                return;
            }

            KeypadSystem keypad = __instance.__4__this;
            if (keypad != null && keypad.currentDifficulty != null)
            {
                float diffValue = ai;
                keypad.currentDifficulty.Value = ai;

                if (diffValue != 0f)
                {
                    float unclampedFactor = diffValue / 20f;
                    float randomOffset = UnityEngine.Random.Range(0f, 20f);
                    float waitSeconds = Mathf.Max(1f, unclampedFactor * -20f + 30f + randomOffset);
                    __instance.__2__current = new WaitForSeconds(waitSeconds);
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