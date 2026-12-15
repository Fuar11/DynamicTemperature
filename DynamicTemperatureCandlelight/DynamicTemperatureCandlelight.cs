using MelonLoader;
using HarmonyLib;
using Candlelight;
using DynamicTemperature;
using Il2Cpp;
using UnityEngine;

namespace DynamicTemperatureCandlelight
{
    public class DynamicTemperatureCandlelight : MelonMod
    {
        public override void OnInitializeMelon()
        {
            MelonLogger.Msg("DynamicTemperatureCandlelight loaded!");
        }

        [HarmonyPatch(typeof(CandleItem), nameof(CandleItem.turnOn))]
        internal class CandleTurnOnPatch
        {
            static void Postfix(CandleItem __instance)
            {
                DynamicTemperature.DynamicTemperature.dtManager.RegisterGearItemHeater(__instance.candleGearItem);
            }
        }

        [HarmonyPatch(typeof(CandleItem), nameof(CandleItem.Update))]
        internal class CandleUpdatePatch
        {
            static void Prefix(CandleItem __instance)
            {
                if (!__instance.isLit) return;

                DynamicTempSim? ww = DynamicTemperature.DynamicTemperature.dtManager.GetSpaceAssociatedWithGearItem(__instance.candleGearItem);
                if (ww is null) return;

                ww.Heat(90);
            }
        }

        [HarmonyPatch(typeof(CandleItem), nameof(CandleItem.turnOff))]
        internal class CandleTurnOffPatch
        {
            static void Postfix(CandleItem __instance)
            {
                string id = DynamicTemperature.DynamicTempManager.GetGearItemId(__instance.candleGearItem);
                DynamicTemperature.DynamicTemperature.dtManager.UnregisterHeater(id);
            }
        }

        [HarmonyPatch(typeof(DynamicTempManager), nameof(DynamicTempManager.LeaveIndoorScene))]
        internal class LeaveIndoorSceneWithCandlesPatch
        {
            static void Prefix(DynamicTempManager __instance)
            {
                DynamicTempSim? ww = DynamicTemperature.DynamicTemperature.dtManager.GetCurrentSpace();
                if (ww is null) return;

                CandleItem[] allCandles = GameObject.FindObjectsOfType<CandleItem>();
                foreach (CandleItem candle in allCandles)
                {
                    if (!candle.isLit) continue;
                    string id = DynamicTemperature.DynamicTempManager.GetGearItemId(candle.candleGearItem);
                    float remainingTime = Candlelight_Main.isEndless ? float.PositiveInfinity : Candlelight_Main.currentBurntimeSetting * 3600 - candle.burnTime * 3600;
                    ww.AddTrackedHeatSource("CANDLE", id, 90, remainingTime);
                }
            }
        }

        [HarmonyPatch(typeof(DynamicTempManager), nameof(DynamicTempManager.LeaveOutdoorScene))]
        internal class LeaveOutdoorSceneWithCandlesPatch
        {
            static void Prefix(DynamicTempManager __instance)
            {
                IndoorSpaceTrigger[] triggers = GameObject.FindObjectsOfType<IndoorSpaceTrigger>();
                List<DynamicTempSim> wallComponents = new List<DynamicTempSim>();

                foreach (IndoorSpaceTrigger ist in triggers)
                {
                    string name = __instance.GetIndoorSpaceName(ist);
                    DynamicTempSim? ww = __instance.TrackedSpaces.ContainsKey(name) && __instance.TrackedSpaces[name] is not null ? __instance.TrackedSpaces[name].GetComponent<DynamicTempSim>() : null;
                    if (ww is not null) wallComponents.Add(ww);
                }

                Dictionary<string, CandleItem> candlesPresent = new Dictionary<string, CandleItem>();
                CandleItem[] allCandles = GameObject.FindObjectsOfType<CandleItem>();
                foreach (CandleItem candle in allCandles)
                {
                    candlesPresent[DynamicTempManager.GetGearItemId(candle.candleGearItem)] = candle;
                }

                foreach (KeyValuePair<string, DynamicTempSim> entry in __instance.RegisteredHeaters)
                {
                    if (!wallComponents.Contains(entry.Value) || !candlesPresent.ContainsKey(entry.Key)) continue;

                    CandleItem candle = candlesPresent[entry.Key];
                    string id = DynamicTemperature.DynamicTempManager.GetGearItemId(candle.candleGearItem);
                    float remainingTime = Candlelight_Main.isEndless ? float.PositiveInfinity : Candlelight_Main.currentBurntimeSetting * 3600 - candle.burnTime * 3600;
                    entry.Value.AddTrackedHeatSource("CANDLE", id, 90, remainingTime);
                }
            }
        }
    }
}