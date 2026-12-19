using Candlelight;
using DynamicTemperature.Utilities;
using FireOverhaul.Component;
using FireOverhaul.Simulation;
using HarmonyLib;
using Il2Cpp;
using Il2CppEasyRoads3Dv3;
using Il2CppTLD.Gear;
using Il2CppTLD.Placement;
using MelonLoader;
using System.Collections;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace DynamicTemperature
{
    public class DynamicTempManager
    {
        static string ScriptName = "SCRIPT_Heating";

        public string? CurrentSpace;
        public string? CurrentSpaceMeta;
        public DynamicTempSim? CurrentWalls;
        public GameObject? Instance;

        public Dictionary<string, GameObject> TrackedSpaces = new Dictionary<string, GameObject>();
        public Dictionary<string, DynamicTempSim> RegisteredHeaters = new Dictionary<string, DynamicTempSim>();

        public void LoadData()
        {
            if (Instance is null) return;
            TrackedSpaces.Clear();
            RegisteredHeaters.Clear();
            if (DynamicTemperature.fireOverhaulInstalled) FireOverhaulInternal.Clear();  // copies from before the load are stale

            SaveManager saveManager = DynamicTemperature.saveManager;
            DynamicTempManagerProxy dataToLoad = saveManager.LoadSpaceManager();

            CurrentSpace = dataToLoad.CurrentSpace;

            foreach (KeyValuePair<string, DynamicTempSimProxy> trackedSpace in dataToLoad.TrackedSpaces)
            {
                // Saves from before a space was excluded can still contain its sim; drop it.
                if (DynamicTemperature.IsExcludedSpace(trackedSpace.Key)) continue;

                GameObject go = new GameObject(trackedSpace.Key);
                go.transform.parent = Instance.transform;

                DynamicTempSim ww = go.AddComponent<DynamicTempSim>();
                ww.LoadData(trackedSpace.Value);
                TrackedSpaces.Add(trackedSpace.Key, go);

                if (trackedSpace.Key == CurrentSpace) CurrentWalls = ww;
            }

            foreach (KeyValuePair<string, string> registeredFire in dataToLoad.RegisteredFires)
            {
                if (TrackedSpaces.ContainsKey(registeredFire.Value) && TrackedSpaces[registeredFire.Value]) RegisteredHeaters.Add(
                    registeredFire.Key,
                    TrackedSpaces[registeredFire.Value].GetComponent<DynamicTempSim>()
                );
            }
        }

        public void SaveData()
        {
            if (Instance is null) return;

            SaveManager saveManager = DynamicTemperature.saveManager;
            DynamicTempManagerProxy dataToSave = new DynamicTempManagerProxy();

            dataToSave.CurrentSpace = CurrentSpace;

            foreach (KeyValuePair<string, DynamicTempSim> registeredFire in RegisteredHeaters)
            {
                string name = registeredFire.Value.gameObject.name;
                dataToSave.RegisteredFires.Add(registeredFire.Key, name);
            }

            foreach (KeyValuePair<string, GameObject> trackedSpace in TrackedSpaces)
            {
                DynamicTempSimProxy ww = trackedSpace.Value.GetComponent<DynamicTempSim>().SaveData();
                dataToSave.TrackedSpaces.Add(trackedSpace.Key, ww);
            }

            saveManager.SaveSpaceManager(dataToSave);
        }

        [HarmonyPatch(typeof(SaveGameSystem), nameof(SaveGameSystem.SaveSceneData))]
        internal class SaveGamePatch
        {
            static void Postfix()
            {
                DynamicTemperature.dtManager.SaveData();
            }
        }

        public void Init()
        {
            GameObject instance = GameObject.Find(ScriptName);
            if (instance is null)
            {
                instance = new GameObject(ScriptName);
                instance.AddComponent<Preserve>();
            }
            Instance = instance;
            LoadData();
        }

        public void Deinit()
        {
            if (Instance is null) return;
            Preserve p = Instance.GetComponent<Preserve>();
            p.Destroy();
            Instance = null;
        }

        public bool IsInitialized()
        {
            return Instance is not null;
        }

        public string? GetCurrentSpaceName()
        {
            return CurrentSpace;
        }

        public DynamicTempSim? GetCurrentSpace()
        {
            if (CurrentWalls is not null) return CurrentWalls;
            if (CurrentSpace is not null && TrackedSpaces.ContainsKey(CurrentSpace))
            {
                GameObject go = TrackedSpaces[CurrentSpace];
                CurrentWalls = go.GetComponent<DynamicTempSim>();
                if (CurrentWalls is not null) return CurrentWalls;
            }
            return null;
        }

        public void EnterIndoorScene(string sceneName)
        {
            CurrentSpace = sceneName;
            if (TrackedSpaces.ContainsKey(sceneName)) TrackedSpaces[sceneName].GetComponent<DynamicTempSim>().RemoveTrackedHeatSources();
            EnsureCurrentSpaceExists();
        }

        public void LeaveIndoorScene()
        {
            string? sceneName = CurrentSpace;
            DynamicTempSim? ww = CurrentWalls;

            if (sceneName is null || ww is null) return;

            GearItem? itemInHands = GameManager.GetPlayerManagerComponent().m_ItemInHands;

            Fire[] allFires = GameObject.FindObjectsOfType<Fire>();
            foreach (Fire f in allFires)
            {
                if (f is null) continue;
                if (f.GetRemainingLifeTimeSeconds() < 1) continue;
                string pdid = f.GetComponent<ObjectGuid>().PDID;
                ww.AddTrackedHeatSource("FIRE", pdid, GetTrackedFirePower(f, pdid), f.GetRemainingLifeTimeSeconds());
            }

            FlareItem[] allFlares = GameObject.FindObjectsOfType<FlareItem>();
            foreach (FlareItem flare in allFlares)
            {
                if (flare is null) continue;
                if (!flare.IsBurning()) continue;
                if (itemInHands is not null && itemInHands == flare.m_GearItem) continue;
                string id = GetGearItemId(flare.m_GearItem);
                ww.AddTrackedHeatSource("FLARE", id, HeatSourceValues.FLARE_POWER, flare.GetNormalizedBurnTimeLeft() * flare.GetModifiedBurnLifetimeMinutes() * 60);
            }

            TorchItem[] allTorches = GameObject.FindObjectsOfType<TorchItem>();
            foreach (TorchItem torch in allTorches)
            {
                if (torch is null) continue;
                if (!torch.IsBurning()) continue;
                if (itemInHands is not null && itemInHands == torch.m_GearItem) continue;
                string id = GetGearItemId(torch.m_GearItem);
                ww.AddTrackedHeatSource("TORCH", id, HeatSourceValues.TORCH_POWER, (1 - torch.GetBurnProgress()) * torch.GetModifiedBurnLifetimeMinutes() * 60);
            }

            KeroseneLampItem[] allLamps = GameObject.FindObjectsOfType<KeroseneLampItem>();
            foreach (KeroseneLampItem lamp in allLamps)
            {
                if (lamp is null) continue;
                if (!lamp.IsOn()) continue;
                if (itemInHands is not null && itemInHands == lamp.m_GearItem) continue;
                string id = GetGearItemId(lamp.m_GearItem);
                ww.AddTrackedHeatSource("LAMP", id, HeatSourceValues.LAMP_POWER, (lamp.m_CurrentFuelLiters / lamp.GetModifiedFuelBurnLitersPerHour()) * 3600);
            }

            if (DynamicTemperature.candlelightInstalled) CandlelightInternal.TrackCandlesInSpace(ww);

            CurrentSpace = null;
            CurrentWalls = null;
        }

        public void EnterOutdoorScene()
        {
            IndoorSpaceTrigger[] triggers = GameObject.FindObjectsOfType<IndoorSpaceTrigger>();
            foreach (IndoorSpaceTrigger ist in triggers)
            {
                string name = GetIndoorSpaceName(ist);
                if (TrackedSpaces.ContainsKey(name)) TrackedSpaces[name].GetComponent<DynamicTempSim>().RemoveTrackedHeatSources();
            }
        }

        public void LeaveOutdoorScene()
        {
            IndoorSpaceTrigger[] triggers = GameObject.FindObjectsOfType<IndoorSpaceTrigger>();
            List<DynamicTempSim> wallComponents = new List<DynamicTempSim>();

            GearItem? itemInHands = GameManager.GetPlayerManagerComponent().m_ItemInHands;

            Dictionary<string, Fire> firesPresent = new Dictionary<string, Fire>();
            Fire[] allFires = GameObject.FindObjectsOfType<Fire>();
            foreach (Fire f in allFires)
            {
                if (f is null) continue;
                firesPresent[GetFireId(f.gameObject)] = f;
            }

            Dictionary<string, FlareItem> flaresPresent = new Dictionary<string, FlareItem>();
            FlareItem[] allFlares = GameObject.FindObjectsOfType<FlareItem>();
            foreach (FlareItem flare in allFlares)
            {
                if (flare is null) continue;
                flaresPresent[GetGearItemId(flare.m_GearItem)] = flare;
            }

            Dictionary<string, TorchItem> torchesPresent = new Dictionary<string, TorchItem>();
            TorchItem[] allTorches = GameObject.FindObjectsOfType<TorchItem>();
            foreach (TorchItem torch in allTorches)
            {
                if (torch is null) continue;
                torchesPresent[GetGearItemId(torch.m_GearItem)] = torch;
            }

            Dictionary<string, KeroseneLampItem> lampsPresent = new Dictionary<string, KeroseneLampItem>();
            KeroseneLampItem[] allLamps = GameObject.FindObjectsOfType<KeroseneLampItem>();
            foreach (KeroseneLampItem lamp in allLamps)
            {
                if (lamp is null) continue;
                lampsPresent[GetGearItemId(lamp.m_GearItem)] = lamp;
            }

            foreach (IndoorSpaceTrigger ist in triggers)
            {
                string name = GetIndoorSpaceName(ist);
                DynamicTempSim? ww = TrackedSpaces.ContainsKey(name) && TrackedSpaces[name] is not null ? TrackedSpaces[name].GetComponent<DynamicTempSim>() : null;
                if (ww is not null) wallComponents.Add(ww);
            }

            foreach (KeyValuePair<string, DynamicTempSim> entry in RegisteredHeaters)
            {
                if (!wallComponents.Contains(entry.Value)) continue;
                if (firesPresent.ContainsKey(entry.Key))
                {
                    Fire f = firesPresent[entry.Key];
                    if (f.GetRemainingLifeTimeSeconds() < 1) continue;
                    string pdid = f.GetComponent<ObjectGuid>().PDID;
                    entry.Value.AddTrackedHeatSource("FIRE", pdid, GetTrackedFirePower(f, pdid), f.GetRemainingLifeTimeSeconds());
                    continue;
                }
                if (flaresPresent.ContainsKey(entry.Key))
                {
                    FlareItem flare = flaresPresent[entry.Key];
                    if (itemInHands is not null && itemInHands == flare.m_GearItem) continue;
                    entry.Value.AddTrackedHeatSource("FLARE", GetGearItemId(flare.m_GearItem), HeatSourceValues.FLARE_POWER, flare.GetNormalizedBurnTimeLeft() * flare.GetModifiedBurnLifetimeMinutes() * 60);
                    continue;
                }
                if (torchesPresent.ContainsKey(entry.Key))
                {
                    TorchItem torch = torchesPresent[entry.Key];
                    if (itemInHands is not null && itemInHands == torch.m_GearItem) continue;
                    entry.Value.AddTrackedHeatSource("TORCH", GetGearItemId(torch.m_GearItem), HeatSourceValues.TORCH_POWER, (1 - torch.GetBurnProgress()) * torch.GetModifiedBurnLifetimeMinutes() * 60);
                    continue;
                }
                if (lampsPresent.ContainsKey(entry.Key))
                {
                    KeroseneLampItem lamp = lampsPresent[entry.Key];
                    if (itemInHands is not null && itemInHands == lamp.m_GearItem) continue;
                    entry.Value.AddTrackedHeatSource("LAMP", GetGearItemId(lamp.m_GearItem), HeatSourceValues.LAMP_POWER, (lamp.m_CurrentFuelLiters / lamp.GetModifiedFuelBurnLitersPerHour()) * 3600);
                }
            }

            if (DynamicTemperature.candlelightInstalled) CandlelightInternal.TrackRegisteredCandles(this, wallComponents);

            CurrentSpace = null;
            CurrentWalls = null;
        }

        public string GetIndoorSpaceName(IndoorSpaceTrigger ist)
        {
            GameObject go = ist.gameObject;

            List<GameObject> parents = GetAllParentObjects(go);

            if (parents.Any(obj => obj.name.ToLowerInvariant().Contains("cave")))
            {
                return "SmallCave";
            }

            ObjectGuid id = ist.GetComponent<ObjectGuid>();
            return id.PDID;
        }

        private List<GameObject> GetAllParentObjects(GameObject child)
        {
            List<GameObject> parents = new List<GameObject>();
            Transform currentTransform = child.transform;

            // Loop until the current transform has no parent
            while (currentTransform.parent != null)
            {
                // Move up one level in the hierarchy
                currentTransform = currentTransform.parent;
                // Add the parent GameObject to the list
                parents.Add(currentTransform.gameObject);
            }

            return parents;
        }

        public void EnterIndoorSpace(IndoorSpaceTrigger ist)
        {
            string name = GetIndoorSpaceName(ist);
            CurrentSpace = name;
            if (CurrentSpace == "SmallCave") CurrentSpaceMeta = "SmallCave";
            //Melon<DynamicTemperature>.Logger.Msg("Entering space named " + name);
            EnsureCurrentSpaceExists();
        }

        [HarmonyPatch(typeof(IndoorSpaceTrigger), nameof(IndoorSpaceTrigger.OnTriggerEnter))]
        internal class IndoorSpaceTriggerOnEnterPatch
        {
            static void Postfix(IndoorSpaceTrigger __instance)
            {
                __instance.m_UseOutdoorTemperature = false;
                DynamicTemperature.dtManager.EnterIndoorSpace(__instance);
            }
        }

        public void Leave()
        {
            CurrentSpace = null;
            CurrentSpaceMeta = null;
            CurrentWalls = null;
        }

        [HarmonyPatch(typeof(IndoorSpaceTrigger), nameof(IndoorSpaceTrigger.OnTriggerExit))]
        internal class IndoorSpaceTriggerOnExitPatch
        {
            static void Postfix(IndoorSpaceTrigger __instance)
            {
                DynamicTemperature.dtManager.Leave();
            }
        }

        // Gives the space the player just entered a sim if it doesn't have one yet.
        private void EnsureCurrentSpaceExists()
        {
            if (CurrentSpace is null) return;
            if (GetCurrentSpace() is null) CreateNewSpace();
        }

        public DynamicTempSim? CreateNewSpace()
        {
            if (CurrentSpace is null) return null;
            if (DynamicTemperature.IsExcludedSpace(CurrentSpace)) return null;

            GameObject go = new GameObject();
            go.name = CurrentSpace;
            DynamicTempSim ww = go.AddComponent<DynamicTempSim>();
            if (Instance is null) DynamicTemperature.dtManager.Init();
            if (Instance is not null) go.transform.parent = Instance.transform;

            CurrentWalls = ww;
            CurrentWalls.Name = CurrentSpace;
            TrackedSpaces[CurrentSpace] = go;
            ww.Profile = DynamicTemperature.LoadSceneProfile(CurrentSpaceMeta is not null ? CurrentSpaceMeta : CurrentSpace);
            ww.ResetToEquilibrium();

            return ww;
        }

        public bool HasRegisteredHeaters(DynamicTempSim ww)
        {
            return RegisteredHeaters.ContainsValue(ww);
        }

        public void RemoveIrrelevantSpace(DynamicTempSim ww)
        {
            TrackedSpaces.Remove(ww.Name);
        }

        static string GetFireId(GameObject fire)
        {
            ObjectGuid og = fire.GetComponent<ObjectGuid>();
            return og.PDID;
        }

        public static string GetGearItemId(GearItem gi)
        {
            return gi.m_InstanceID.ToString();
        }

        public void RegisterFire(Fire fire)
        {
            if (GetCurrentSpaceName() is null) return;
            DynamicTempSim? ww = GetCurrentSpace();
            if (ww is null)
            {
                ww = CreateNewSpace();
                if (ww is null) return;  // excluded space
            }
            string id = GetFireId(fire.gameObject);
            if (!RegisteredHeaters.ContainsKey(id)) RegisteredHeaters[id] = ww!;
        }

        public void RegisterGearItemHeater(GearItem heater)
        {
            if (GetCurrentSpaceName() is null) return;
            DynamicTempSim? ww = GetCurrentSpace();
            if (ww is null)
            {
                ww = CreateNewSpace();
                if (ww is null) return;  // excluded space
            }
            string id = GetGearItemId(heater);
            if (!RegisteredHeaters.ContainsKey(id)) RegisteredHeaters[id] = ww!;
        }

        public void UnregisterHeater(string id)
        {
            if (RegisteredHeaters.ContainsKey(id)) RegisteredHeaters.Remove(id);
        }



        [HarmonyPatch(typeof(Fire), nameof(Fire.TurnOn))]
        internal class FireRegisterPatch
        {
            static void Postfix(Fire __instance)
            {
                DynamicTemperature.dtManager.RegisterFire(__instance);
            }
        }

        [HarmonyPatch(typeof(Fire), nameof(Fire.TurnOff))]
        internal class FireUnregisterPatch
        {
            static void Postfix(Fire __instance)
            {
                string id = GetFireId(__instance.gameObject);
                DynamicTemperature.dtManager.UnregisterHeater(id);
            }
        }

        static void TryRegisterGearItem(GearItem gi)
        {
            if (gi.m_FlareItem is not null && gi.m_FlareItem.IsBurning())
            {
                DynamicTemperature.dtManager.RegisterGearItemHeater(gi);
                return;
            }

            if (gi.m_TorchItem is not null && gi.m_TorchItem.IsBurning())
            {
                DynamicTemperature.dtManager.RegisterGearItemHeater(gi);
                return;
            }

            if (gi.m_KeroseneLampItem is not null && gi.m_KeroseneLampItem.IsOn())
            {
                DynamicTemperature.dtManager.RegisterGearItemHeater(gi);
            }
        }

        [HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.Throw))]
        internal class ThrownGearItemRegisterPatch
        {
            static void Postfix(GearItem gi)
            {
                DynamicTempManager.TryRegisterGearItem(gi);
            }
        }

        [HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.Drop))]
        internal class DropGearItemRegisterPatch
        {
            static void Postfix(GameObject go)
            {
                GearItem gi = go.GetComponent<GearItem>();
                DynamicTempManager.TryRegisterGearItem(gi);
            }
        }

        [HarmonyPatch(typeof(FlareItem), nameof(FlareItem.BurnOut))]
        internal class FlareBurningOutPatch
        {
            static void Postfix(FlareItem __instance)
            {
                string id = DynamicTempManager.GetGearItemId(__instance.m_GearItem);
                DynamicTemperature.dtManager.UnregisterHeater(id);
            }
        }

        [HarmonyPatch(typeof(TorchItem), nameof(TorchItem.Extinguish))]
        internal class TorchItemBurningOutPatch
        {
            static void Postfix(TorchItem __instance)
            {
                string id = DynamicTempManager.GetGearItemId((__instance.m_GearItem));
                DynamicTemperature.dtManager.UnregisterHeater(id);
            }
        }

        public GameObject? ObjectToPlace;

        [HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.StartPlaceMesh), new Type[] { typeof(GameObject), typeof(float), typeof(PlaceMeshFlags), typeof(PlaceMeshRules) })]
        internal class RememberObjectToPlacePatch
        {
            static void Postfix(GameObject objectToPlace)
            {
                DynamicTemperature.dtManager.ObjectToPlace = objectToPlace;
            }
        }

        [HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.ExitMeshPlacement))]
        internal class ForgetObjectToPlacePatch
        {
            static void Postfix()
            {
                if (DynamicTemperature.dtManager.ObjectToPlace is not null) DynamicTemperature.dtManager.ObjectToPlace = null;
            }
        }

        [HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.PlaceMeshInWorld))]
        internal class PlaceObjectToPlacePatch
        {
            static void Postfix()
            {
                if (DynamicTemperature.dtManager.ObjectToPlace is not null)
                {
                    GearItem? gi = DynamicTemperature.dtManager.ObjectToPlace.GetComponent<GearItem>();
                    if (gi is null) return;
                    DynamicTempManager.TryRegisterGearItem(gi);
                }
            }
        }

        [HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.ProcessPickupItemInteraction))]
        internal class UnregisterObjectPickedUpPatch
        {
            static void Postfix(GearItem item)
            {
                if (item.m_FlareItem is null && item.m_TorchItem is null && item.m_KeroseneLampItem is null) return;
                string id = DynamicTempManager.GetGearItemId(item);
                DynamicTemperature.dtManager.UnregisterHeater(id);
            }
        }

        public DynamicTempSim? GetSpaceAssociatedWithFire(GameObject fire)
        {
            string id = GetFireId(fire);
            if (RegisteredHeaters.ContainsKey(id)) return RegisteredHeaters[id];
            return null;
        }

        public DynamicTempSim? GetSpaceAssociatedWithGearItem(GearItem gi)
        {
            string id = GetGearItemId(gi);
            if (RegisteredHeaters.ContainsKey(id)) return RegisteredHeaters[id];
            return null;
        }

        // Power of a fire in a scene the player is leaving. With FireOverhaul, its simulation keeps running
        // (see FireOverhaulInternal) and updates the power as it burns; otherwise a flat value.
        private static float GetTrackedFirePower(Fire fire, string pdid)
        {
            if (DynamicTemperature.fireOverhaulInstalled && FireOverhaulInternal.TryStartTracking(fire.gameObject, pdid, out float power))
                return power;
            return HeatSourceValues.FIRE_POWER;
        }

        [HarmonyPatch(typeof(HeatSource), nameof(HeatSource.Update))]
        internal class HeatSourceUpdatePatch
        {
            static void Prefix(HeatSource __instance)
            {
                Fire? fire = __instance.gameObject.GetComponent<Fire>();
                if (fire is null) return;
                if (__instance.m_TempIncrease < 1) return;

                DynamicTempSim? ww = DynamicTemperature.dtManager.GetSpaceAssociatedWithFire(__instance.gameObject);
                if (ww is null) return;

                float power;
                if (!DynamicTemperature.fireOverhaulInstalled || !FireOverhaulInternal.TryGetPower(__instance.gameObject, out power))
                    power = HeatSourceValues.FIRE_TEMP_POWER_PER_C * __instance.m_TempIncrease; //vanilla fire
                ww.Heat(power);
            }
        }

        [HarmonyPatch(typeof(FlareItem), nameof(FlareItem.Update))]
        internal class FlareItemUpdatePatch
        {
            static void Prefix(FlareItem __instance)
            {
                if (!__instance.IsBurning()) return;

                DynamicTempSim? ww = DynamicTemperature.dtManager.GetSpaceAssociatedWithGearItem(__instance.m_GearItem);
                if (ww is null) return;

                ww.Heat(1000);
            }
        }

        [HarmonyPatch(typeof(TorchItem), nameof(TorchItem.Update))]
        internal class TorchItemUpdatePatch
        {
            static void Prefix(TorchItem __instance)
            {
                if (!__instance.IsBurning()) return;

                DynamicTempSim? ww = DynamicTemperature.dtManager.GetSpaceAssociatedWithGearItem(__instance.m_GearItem);
                if (ww is null) return;

                ww.Heat(800);
            }
        }

        [HarmonyPatch(typeof(KeroseneLampItem), nameof(KeroseneLampItem.Update))]
        internal class KeroseneLampItemUpdatePatch
        {
            static void Prefix(KeroseneLampItem __instance)
            {
                if (!__instance.IsOn()) return;

                DynamicTempSim? ww = DynamicTemperature.dtManager.GetSpaceAssociatedWithGearItem(__instance.m_GearItem);
                if (ww is null) return;

                ww.Heat(1200);
            }
        }

        // Everything that touches FireOverhaul's types
        internal static class FireOverhaulInternal
        {
            private const float STEP_SIZE = 60f;  // game seconds per step
            private const int MAX_STEPS = 200;    // steps per frame before steps get longer

            private const float HEAT_SHARE_WOOD_STOVE = 0.7f; //amount of heat shared by a fire into the air via convection
            private const float HEAT_SHARE_FIREPLACE = 0.25f;
            private const float HEAT_SHARE_CAMPFIRE = 0.9f;
            private const float HEAT_SHARE_FORGE = 0.5f;

            // Not saved after loading, a tracked fire keeps its last power value until its time runs out.
            private static readonly Dictionary<string, object> trackedFires = new Dictionary<string, object>();

            [MethodImpl(MethodImplOptions.NoInlining)]
            internal static bool TryGetPower(GameObject fireObject, out float power)
            {
                power = 0f;
                FireOverhaulComponent? fo = fireObject.GetComponent<FireOverhaulComponent>();
                if (fo is null || fo.fireSim is null) return false;
                power = fo.fireSim.totalUnweightedPower * GetHeatShare(fo.fireSim);
                return true;
            }

            internal static float GetHeatShare(FireSimulation sim)
            {

                if(sim.type == FireOverhaul.Enums.FireType.WoodStove) return HEAT_SHARE_WOOD_STOVE;
                if(sim.type == FireOverhaul.Enums.FireType.Fireplace) return HEAT_SHARE_FIREPLACE;
                if(sim.type == FireOverhaul.Enums.FireType.Campfire || sim.type == FireOverhaul.Enums.FireType.FireBarrel || sim.type == FireOverhaul.Enums.FireType.RimGrill) return HEAT_SHARE_CAMPFIRE;
                if(sim.type == FireOverhaul.Enums.FireType.Forge) return HEAT_SHARE_FORGE;

                return HEAT_SHARE_CAMPFIRE;
            }

            // Starts tracking a fire in a scene the player is leaving and keeps a copy of its simulation to run while away.
            [MethodImpl(MethodImplOptions.NoInlining)]
            internal static bool TryStartTracking(GameObject fireObject, string pdid, out float power)
            {
                power = 0f;
                FireOverhaulComponent? fo = fireObject.GetComponent<FireOverhaulComponent>();
                if (fo is null || fo.fireSim is null) return false;
                trackedFires[pdid] = fo.fireSim.Clone();
                power = fo.fireSim.totalUnweightedPower * GetHeatShare(fo.fireSim);
                return true;
            }


            [MethodImpl(MethodImplOptions.NoInlining)]
            internal static void StepTracked(TrackedHeatSource source, float seconds, float ambientTemperature)
            {
                if (!trackedFires.TryGetValue(source.PDID, out object? stored) || stored is not FireSimulation fireSim) return;

                fireSim.ambientTemperature = ambientTemperature;

                float timeRemaining = seconds;
                float stepSize = Mathf.Max(STEP_SIZE, seconds / MAX_STEPS);
                int i = 0;
                while (timeRemaining > 0 && i < MAX_STEPS)
                {
                    float dt = Mathf.Min(timeRemaining, stepSize);
                    fireSim.Step(dt);
                    timeRemaining -= dt;
                    i++;
                }

                source.Power = fireSim.totalUnweightedPower * GetHeatShare(fireSim);
            }

            internal static void StopTracking(string pdid)
            {
                trackedFires.Remove(pdid);
            }

            internal static void Clear()
            {
                trackedFires.Clear();
            }
        }

        // Everything that touches Candlelight types
        // Its methods are patched by hand from ApplyPatches instead of with HarmonyPatch attributes. Harmony reads those
        // attributes for every class at startup, and naming CandleItem there would throw when Candlelight isn't installed.
        internal static class CandlelightInternal
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            internal static void ApplyPatches(HarmonyLib.Harmony harmony)
            {
                harmony.Patch(AccessTools.Method(typeof(CandleItem), nameof(CandleItem.turnOn)),
                    postfix: new HarmonyMethod(typeof(CandlelightInternal), nameof(OnTurnOn)));
                harmony.Patch(AccessTools.Method(typeof(CandleItem), nameof(CandleItem.turnOff)),
                    postfix: new HarmonyMethod(typeof(CandlelightInternal), nameof(OnTurnOff)));
                harmony.Patch(AccessTools.Method(typeof(CandleItem), nameof(CandleItem.Update)),
                    prefix: new HarmonyMethod(typeof(CandlelightInternal), nameof(OnUpdate)));
            }

            private static void OnTurnOn(CandleItem __instance)
            {
                DynamicTemperature.dtManager.RegisterGearItemHeater(__instance.candleGearItem);
            }

            private static void OnTurnOff(CandleItem __instance)
            {
                DynamicTemperature.dtManager.UnregisterHeater(GetGearItemId(__instance.candleGearItem));
            }

            private static void OnUpdate(CandleItem __instance)
            {
                if (!__instance.isLit) return;

                DynamicTempSim? ww = DynamicTemperature.dtManager.GetSpaceAssociatedWithGearItem(__instance.candleGearItem);
                if (ww is null) return;

                ww.Heat(HeatSourceValues.CANDLE_POWER);
            }

            // Lit candles in the indoor space the player is leaving keep heating it until they burn out.
            [MethodImpl(MethodImplOptions.NoInlining)]
            internal static void TrackCandlesInSpace(DynamicTempSim ww)
            {
                foreach (CandleItem candle in GameObject.FindObjectsOfType<CandleItem>())
                {
                    if (candle is null || !candle.isLit) continue;
                    ww.AddTrackedHeatSource("CANDLE", GetGearItemId(candle.candleGearItem), HeatSourceValues.CANDLE_POWER, GetRemainingSeconds(candle));
                }
            }

            // Lit candles registered to tracked spaces of the outdoor scene the player is leaving.
            [MethodImpl(MethodImplOptions.NoInlining)]
            internal static void TrackRegisteredCandles(DynamicTempManager manager, List<DynamicTempSim> spaces)
            {
                foreach (CandleItem candle in GameObject.FindObjectsOfType<CandleItem>())
                {
                    if (candle is null || !candle.isLit) continue;
                    string id = GetGearItemId(candle.candleGearItem);
                    if (!manager.RegisteredHeaters.TryGetValue(id, out DynamicTempSim? ww) || !spaces.Contains(ww)) continue;
                    ww.AddTrackedHeatSource("CANDLE", id, HeatSourceValues.CANDLE_POWER, GetRemainingSeconds(candle));
                }
            }

            // Burn time left, in seconds. Infinite candles never run out.
            private static float GetRemainingSeconds(CandleItem candle)
            {
                if (Candlelight_Main.isEndless) return float.PositiveInfinity;
                return (Candlelight_Main.currentBurntimeSetting - candle.burnTime) * 3600f;
            }
        }
    }
}
