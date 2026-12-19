using MelonLoader;
using UnityEngine;
using Il2CppInterop;
using Il2CppInterop.Runtime.Injection; 
using System.Collections;
using Il2Cpp;
using MelonLoader.Utils;
using TLD.TinyJSON;
using HarmonyLib;
using ModSettings;
using DynamicTemperature.Utilities;
using UnityEngine.Events;
using Il2CppTLD.Interactions;

namespace DynamicTemperature
{
	public class DynamicTemperature : MelonMod
	{
        public static DynamicTempManager dtManager = new DynamicTempManager();

        public static readonly string MODS_FOLDER_PATH = Path.Combine(MelonEnvironment.ModsDirectory, "DynamicTemperature");
        public static Dictionary<GameObject, string> fires = new Dictionary<GameObject, string>();
        public static Dictionary<string, string> indoorSpaces = new Dictionary<string, string>(); //no loading screens
        public static readonly string[] excludedSpaceKeywords = { "cave", "mine", "tunnel", "LighthouseBIronRoad", "StoneChurch" };
        internal static SaveManager saveManager = new SaveManager();
        internal static Settings settings = new Settings();

        public static bool fireOverhaulInstalled;
        public static bool candlelightInstalled;
        public override void OnInitializeMelon()
		{
            settings.AddToModSettings("DynamicTemperature");
            LoadIndoorSpaces();
			MelonLogger.Msg("DynamicTemperature loaded!");

            fireOverhaulInstalled = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "FireOverhaul");
            candlelightInstalled = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "Candlelight");

            // Candlelight's methods are patched by hand: [HarmonyPatch] attributes naming its types would fail to load without it.
            if (candlelightInstalled) DynamicTempManager.CandlelightInternal.ApplyPatches(HarmonyInstance);
        }

        public override void OnUpdate()
        {
            MeasureTool.Update();
        }

        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            string sceneNameLower = sceneName.ToLowerInvariant();

            if (sceneNameLower.Contains("empty")) return;

            if (sceneNameLower.Contains("menu") || sceneNameLower.Contains("boot"))
            {
                if (dtManager.IsInitialized()) dtManager.Deinit();
                return;
            }

            if (!dtManager.IsInitialized()) dtManager.Init();

            if (!GameManager.GetWeatherComponent().IsIndoorScene())
            {
                DynamicTemperature.dtManager.EnterOutdoorScene();
                return;
            }

            if (!sceneName.Contains("_SANDBOX") && !sceneName.Contains("_DLC") && !sceneName.Contains("_WILDLIFE"))
            {
                dtManager.EnterIndoorScene(sceneName);
            }
        }

        [HarmonyPatch(typeof(LoadScene), nameof(LoadScene.PerformSceneLoad))]
        internal class LoadScenePerformPatch
        {
            static void Prefix()
            {
                if (GameManager.GetWeatherComponent().IsIndoorScene())
                {
                    DynamicTemperature.dtManager.LeaveIndoorScene();
                    return;
                }
                DynamicTemperature.dtManager.LeaveOutdoorScene();
            }
        }

        public static SceneProfile LoadSceneProfile(string spaceName)
        {

            if (spaceName.ToLowerInvariant().Contains("-"))
            {
                spaceName = FindIndoorSpaceByGUID(spaceName);
            }

            string spaceFile = "scene_" + spaceName + ".json";
            SceneProfile profile;

            if (File.Exists(Path.Combine(DynamicTemperature.MODS_FOLDER_PATH, spaceFile)))
            {
                profile = JSON.Load(File.ReadAllText(Path.Combine(DynamicTemperature.MODS_FOLDER_PATH, spaceFile))).Make<SceneProfile>();
                profile.ResolveTags();
                profile.TransferProperties();
            }
            else
            {
                profile = new SceneProfile();
                profile.TransferProperties();
            }

            profile.Model = new BuildingModel(profile);
            //MelonLogger.Msg(profile.Model.toString());
            return profile;
        }

        public static float GetInsideTemperature()
        {
            TimeOfDay tod = GameManager.GetTimeOfDayComponent();
            Weather w = GameManager.GetWeatherComponent();
            ExperienceModeManager emm = GameManager.GetExperienceModeManagerComponent();

            DynamicTempSim? ww = dtManager.GetCurrentSpace();
            float DeltaTemperature = ww is not null && ww.Profile is not null ? ww.Profile.DeltaTemperature : 0;

            return w.m_BaseTemperature + emm.GetOutdoorTempDropCelcius(tod.GetDayNumber()) * -1 + DeltaTemperature;
        }

        // The outdoor air temperature buildings lose heat to: base + day drop + blizzard drop, without wind chill.
        public static float GetOutdoorTargetTemperature()
        {
            TimeOfDay tod = GameManager.GetTimeOfDayComponent();
            Weather w = GameManager.GetWeatherComponent();
            ExperienceModeManager emm = GameManager.GetExperienceModeManagerComponent();

            return w.m_BaseTemperature + emm.GetOutdoorTempDropCelcius(tod.GetDayNumber()) * -1 + w.m_CurrentBlizzardDegreesDrop;
        }

        public static float GetOutsideTemperature()
        {
            TimeOfDay tod = GameManager.GetTimeOfDayComponent();
            Weather w = GameManager.GetWeatherComponent();
            ExperienceModeManager emm = GameManager.GetExperienceModeManagerComponent();

            return w.m_BaseTemperature + emm.GetOutdoorTempDropCelcius(tod.GetDayNumber()) * -1 + w.m_CurrentBlizzardDegreesDrop + w.m_CurrentWindChill;
        }

        public static void CleanupFires()
        {
            List<GameObject> toRemove = new List<GameObject>();
            foreach (var kvp in fires)
            {
                if (kvp.Key == null)
                    toRemove.Add(kvp.Key);
            }

            if (toRemove.Count > 0)
            {
                foreach (var key in toRemove)
                    fires.Remove(key);

                MelonLogger.Msg($"[DynamicTemperatureFixMod] Cleaned up {toRemove.Count} null fire references.");
            }
        }

        
        public static void LoadIndoorSpaces()
        {

            Dictionary<string, string> dict = DynamicTemperature.indoorSpaces;

            dict.Add("b451484f-4fc5-469f-99e5-fbe4218e68f3", "ForestryLookout");
            dict.Add("17148e0f-a90f-4d23-9c4c-bdeee4a830ab", "AbandonedLookout");
            dict.Add("8b29ee98-3d9f-4ee5-acbb-dded27da5eee", "StoneChurch");
            dict.Add("c4886b0c-e1d7-445c-a871-17b37f57359b", "MountaineersHut");
            dict.Add("b138cff9-dbef-4e37-ae16-ffad66111c8a", "BlackrockWorkshop");
            dict.Add("b0a326f4-b27a-45d0-889e-8ac1ae98136f", "BlackrockBarracks");
            dict.Add("777d66c7-7f9f-4328-b2f6-b53c0caaed01", "BlackrockInfirmiary");
            dict.Add("ab2614de-c778-4cec-aa1f-a3ecf703ca1c", "BlackrockAdmin");
            dict.Add("8e9f6026-82ca-4dc4-94b7-f5a910c284f1", "BlackrockGuardhouse");
            dict.Add("de2aea18-5050-4508-bb25-9e050a60f1ce", "BricklayersRetreat");
            dict.Add("0212c714-bb7f-4056-8d0a-e0b05e9951eb", "MiltonParkOffice");
            dict.Add("a6c46bb6-9df1-49c9-8605-65bdad9190f0", "PensiveLookout");
            dict.Add("9ecbb06b-9bf5-4706-af60-5764b8b342b7", "CanneryWarehouse");
            dict.Add("5fdeee7d-8796-4647-8465-650e19e1af1b", "CanneryWorkshopEntry");
            dict.Add("6a26ef71-113d-47c2-b780-63c72b5b31f3", "CanneryCafeteria");
            dict.Add("d0b7a488-bda8-4dd4-bca1-1d9efffde858", "MaintenanceShedEntry");
            dict.Add("958f074d-65e4-4252-9264-d1eca4b36702", "BranchLineTunnelMaintenance");
            dict.Add("72e0d714-51ce-4ba2-9160-0d365a1f41dc", "VacantDepot");
            dict.Add("d2922081-6981-460b-960b-c9a8cfdc5562", "ControlTower");
            dict.Add("bf8db818-39ef-4ff0-a7ce-37840aafc779", "MindfulCabin");
            dict.Add("618b2b7f-75f4-4d7d-acfd-1565277c70ab", "DriftIslandCabin");
            dict.Add("2c138156-47ed-407c-ae77-ebf324550774", "IdleCampCafeteria");
            dict.Add("32703a2c-c4a4-470e-aec1-2cf5e76d2dcb", "IdleCampCabin");
            dict.Add("9ca23b03-ff96-4c57-9738-912c2407e565", "IdleCampCabin");
            dict.Add("80c6e827-dc5a-4b9a-b63a-0d0f806510ce", "AvalancheCabin");
            dict.Add("1ca91ea0-66b9-4457-bc1a-feefc76e148c", "AvalancheCabin");
            dict.Add("d5123abf-833e-4da6-8a12-991d6f133ec6", "AvalancheCabin");
            dict.Add("98cc9056-6471-428b-b579-45b557e91923", "WeatherStationQuonset");
          
        }

        public static string FindIndoorSpaceByGUID(string GUID)
        {
            return DynamicTemperature.indoorSpaces.GetValueOrDefault(GUID);
        }

        public static bool IsExcludedSpace(string spaceName)
        {
            string name = indoorSpaces.GetValueOrDefault(spaceName) ?? spaceName;
            string nameLower = name.ToLowerInvariant();
            return excludedSpaceKeywords.Any(keyword => nameLower.Contains(keyword.ToLowerInvariant()));
        }
    }
}