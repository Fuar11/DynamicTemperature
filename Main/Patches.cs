using Il2Cpp;
using HarmonyLib;
using UnityEngine;

namespace CoolHome
{
    internal class Patches
    {
        [HarmonyPatch(typeof(Weather), nameof(Weather.CalculateCurrentTemperature))]
        internal class WeatherCalculateCurrentTemperaturePatch
        {
            static void Postfix(Weather __instance)
            {
                WarmingWalls? ww = CoolHome.spaceManager.GetCurrentSpace();
                float deltaTemperature = ww is null ? 0 : ww.GetDeltaTemperature();
                float newTemperature = CoolHome.GetInsideTemperature() + deltaTemperature;
                __instance.m_IndoorTemperatureCelsius = newTemperature;
                GameManager.GetPlayerInVehicle().m_TempIncrease = deltaTemperature;
            }
        }

        [HarmonyPatch(typeof(IncreaseTemperatureTrigger), nameof(IncreaseTemperatureTrigger.OnTriggerEnter))]
        internal class IncreaseTemperatureTriggetDisablePatch
        {
            static void Postfix(IncreaseTemperatureTrigger __instance)
            {
                __instance.m_TempIncrease = 0;
            }
        }

        [HarmonyPatch(typeof(InteriorSpaceManager), "GetFireId")]
        internal static class Patch_GetFireId
        {
            static bool Prefix(ref string __result, GameObject fire)
            {
                // automatikus tisztítás, ha van null kulcs
                CoolHome.CleanupFires();

                if (fire == null)
                {
                    __result = null;
                    return false;
                }

                if (!CoolHome.fires.TryGetValue(fire, out string id))
                {
                    id = fire.name;

                    ObjectGuid guidComponent = fire.GetComponent<ObjectGuid>();
                    if (guidComponent != null)
                    {
                        var guidField = typeof(ObjectGuid).GetField("m_Guid",
                            System.Reflection.BindingFlags.Instance |
                            System.Reflection.BindingFlags.Public |
                            System.Reflection.BindingFlags.NonPublic);

                        if (guidField != null)
                        {
                            object value = guidField.GetValue(guidComponent);
                            if (value != null)
                                id = value.ToString();
                        }
                    }

                    CoolHome.fires[fire] = id;
                }

                __result = id;
                return false;
            }
        }
    }
}
