using Il2Cpp;
using Il2CppTLD.Gear;
using MelonLoader;
using UnityEngine;
using DynamicTemperature.Utilities;

namespace DynamicTemperature
{
    [RegisterTypeInIl2Cpp]
    public class DynamicTempSim : MonoBehaviour
    {
        public string Name = "";
        public SceneProfile? Profile;
        // The three temperatures of the building. The game air temperature is the average of air and inner.
        public double airTemperature;    // °C, the air in the space. Heated by heat sources, follows the inner layer within minutes.
        public double innerWallTemperature;  // °C, the room-facing layer of walls, roof and floor, plus contents. Warms within hours.
        public double outerWallTemperature;  // °C, the rest of the walls, roof and floor. Warms and cools over days.
        private double pendingHeat;  // J added by heat sources since the last step
        private int FramesToCull = 60;
        private List<TrackedHeatSource> TrackedHeatSources = new List<TrackedHeatSource>();

        public List<OpenSurface> seamlessSurfaces = new List<OpenSurface>();

        public SceneProfile GetProfile()
        {
            if (Profile is null) Profile = new SceneProfile();
            return Profile;
        }
        public void LoadData(DynamicTempSimProxy dataToLoad)
        {
            Name = dataToLoad.Name;
            airTemperature = dataToLoad.airTemperature;
            innerWallTemperature = dataToLoad.innerWallTemperature;
            outerWallTemperature = dataToLoad.outerWallTemperature;
            TrackedHeatSources = dataToLoad.trackedHeatSources;
            seamlessSurfaces = dataToLoad.seamlessSurfaces ?? new List<OpenSurface>();  // older saves don't have it
            Profile = DynamicTemperature.LoadSceneProfile(dataToLoad.ProfileName);
        }

        public DynamicTempSimProxy SaveData()
        {
            SaveManager sm = DynamicTemperature.saveManager;
            DynamicTempSimProxy? dataToSave = new DynamicTempSimProxy();

            dataToSave.Name = Name;
            dataToSave.airTemperature = airTemperature;
            dataToSave.innerWallTemperature = innerWallTemperature;
            dataToSave.outerWallTemperature = outerWallTemperature;
            dataToSave.trackedHeatSources = TrackedHeatSources;
            dataToSave.seamlessSurfaces = seamlessSurfaces;
            dataToSave.ProfileName = Profile is null ? "default" : Profile.Name;

            return dataToSave;
        }

        public void Update()
        {
            float totalHeatPower = 0;
            TimeOfDay tod = GameManager.GetTimeOfDayComponent();
            float numSecondsDelta = tod.GetTODSeconds(Time.deltaTime);

            List<TrackedHeatSource> killList = new List<TrackedHeatSource>();
            bool isFireOverhaulInstalled = DynamicTemperature.fireOverhaulInstalled;
            float spaceTemperature = GetTemperature();

            foreach (TrackedHeatSource source in TrackedHeatSources)
            {
                if (isFireOverhaulInstalled && source.Type == "FIRE")
                    DynamicTempManager.FireOverhaulInternal.StepTracked(source, numSecondsDelta, spaceTemperature);

                totalHeatPower += source.Power;
                if (source.Seconds == float.PositiveInfinity) continue;

                source.Seconds -= numSecondsDelta;
                if (source.Seconds < 0)
                {
                    DynamicTemperature.dtManager.UnregisterHeater(source.PDID);
                    if (isFireOverhaulInstalled) DynamicTempManager.FireOverhaulInternal.StopTracking(source.PDID);
                    killList.Add(source);
                }
            }

            foreach (TrackedHeatSource source in killList)
            {
                TrackedHeatSources.Remove(source);
            }

            if (totalHeatPower > 0) Heat(totalHeatPower, numSecondsDelta);

            if (IsPlayerInside()) Heat(GetPlayerHeatPower(), numSecondsDelta);

            if (IsAuroraActive()) AuroraHeat();

            Simulate(numSecondsDelta);
            MaybeEndSim();
        }
        public float GetTemperature()
        {
            // What the player feels; roughly half the air, half the heat radiating off the room-facing surfaces.
            return (float)((airTemperature + innerWallTemperature) / 2.0);
        }
        public void Heat(float rawHeat, float time = 0)
        {
            if (Profile is null) return;
            float power = rawHeat * DynamicTemperature.settings.HeatGainCoefficient;
            TimeOfDay tod = GameManager.GetTimeOfDayComponent();
            float numSecondsDelta = time != 0 ? time : tod.GetTODSeconds(Time.deltaTime);
            pendingHeat += power * numSecondsDelta;
        }

        // Heat from the space's electronics (and heaters, if that setting is on) while an aurora is active.
        public void AuroraHeat()
        {
            if (Profile is null) return;
            float heat = Profile.AuroraPower;
            if (DynamicTemperature.settings.UseAuroraHeaters) heat += Profile.AuroraHeaterPower;
            Heat(heat);
        }

        private static bool IsAuroraActive()
        {
            AuroraManager auroraManager = GameManager.GetAuroraManager();
            return auroraManager != null && auroraManager.IsFullyActive();
        }

        public bool IsSimulated()
        {
            return Profile?.Model is not null;
        }


        private void Simulate(float seconds)
        {
            BuildingModel? model = Profile?.Model;
            if (model is null || seconds <= 0f) return;

            double power = pendingHeat / seconds;
            pendingHeat = 0;

            float outdoorTemp = DynamicTemperature.GetOutdoorTargetTemperature();
            int steps = Mathf.Clamp(Mathf.CeilToInt(seconds / ThermalConstants.STEP_SIZE), 1, ThermalConstants.MAX_STEPS);
            double stepSeconds = (double)seconds / steps;

            double openingConductance = GetOpeningConductance(model);

            for (int i = 0; i < steps; i++)
            {
                CalculateTemperatures(model, stepSeconds, power, outdoorTemp, openingConductance, ref airTemperature, ref innerWallTemperature, ref outerWallTemperature);
            }
        }

        public void ResetToEquilibrium()
        {
            BuildingModel? model = Profile?.Model;
            if (model is null) return;
            GetEquilibrium(model, GetOpeningConductance(model), out airTemperature, out innerWallTemperature, out outerWallTemperature);
            pendingHeat = 0;
        }

        // Where the building settles with no heat sources: an infinitely long step with no power.
        private static void GetEquilibrium(BuildingModel model, double openingConductance, out double airTemp, out double innerTemp, out double outerTemp)
        {
            airTemp = 0;
            innerTemp = 0;
            outerTemp = 0;

            CalculateTemperatures(model, double.PositiveInfinity, 0, DynamicTemperature.GetOutdoorTargetTemperature(), openingConductance,
                ref airTemp, ref innerTemp, ref outerTemp);
        }

        // Extra W/°C from air to outdoor air through open windows/doors, on top of the closed building's drafts and windows.
        // An open window lets air through instead of conducting through glass, so the glass it no longer covers is taken off
        // (never more glass than the building has).
        private double GetOpeningConductance(BuildingModel model)
        {
            float openArea = GetOpenArea();
            if (openArea <= 0f) return 0;

            double airflow = openArea * ThermalConstants.OPENING_AIRFLOW * ThermalConstants.AIR_VOLUMETRIC_HEAT_CAPACITY;
            double glassRemoved = Math.Min(openArea * ThermalConstants.WINDOW_LOSS, model.WindowConductance);
            return airflow - glassRemoved;
        }

        // Finds the air, inner and outer temperatures at the end
        // Each new temperature is a weighted average of everything affecting it
        // its old temperature (weighted by its inertia), its neighbours, outdoor air, the ground and heat sources.
        //   air   <-> inner layer (convection), air -> outdoor (drafts, holes, windows)
        //   inner <-> outer layer (conduction), inner -> outdoor/ground (conduction, but only for surfaces with no outer layer)
        //   outer -> outdoor/ground (conduction)
        private static void CalculateTemperatures(BuildingModel model, double stepSeconds, double power, double outdoorTemp, double openingConductance,
            ref double airTemp, ref double innerTemp, ref double outerTemp)
        {
            double lossCoefficient = DynamicTemperature.settings.HeatLossCoefficient;
            double groundTemp = ThermalConstants.GROUND_TEMPERATURE;

            // How strongly each pair is linked, W/°C.
            double airToInner = model.ConvectionConductance;
            double innerToOuter = model.InnerToOuterConductance;
            double airToOutdoor = (model.DraftConductance + model.WindowConductance + openingConductance) * lossCoefficient;
            double innerToOutdoor = model.InnerToOutdoorConductance * lossCoefficient;
            double innerToGround = model.InnerToGroundConductance * lossCoefficient;
            double outerToOutdoor = model.OuterToOutdoorConductance * lossCoefficient;
            double outerToGround = model.OuterToGroundConductance * lossCoefficient;

            // How strongly each part holds on to its old temperature over this step, W/°C. 0 for an infinite step.
            double airInertia = model.AirCapacity / stepSeconds;
            double innerInertia = model.InnerCapacity / stepSeconds;
            double outerInertia = model.OuterCapacity / stepSeconds;

            double airWeight = airInertia + airToInner + airToOutdoor;
            double innerWeight = innerInertia + airToInner + innerToOuter + innerToOutdoor + innerToGround;
            double outerWeight = outerInertia + innerToOuter + outerToOutdoor + outerToGround;

            double airPull = airInertia * airTemp + power + airToOutdoor * outdoorTemp;
            double innerPull = innerInertia * innerTemp + innerToOutdoor * outdoorTemp + innerToGround * groundTemp;
            double outerPull = outerInertia * outerTemp + outerToOutdoor * outdoorTemp + outerToGround * groundTemp;

            double innerWeightWithOuter = innerWeight;
            double innerPullWithOuter = innerPull;
            if (outerWeight > 0)
            {
                innerWeightWithOuter -= innerToOuter * innerToOuter / outerWeight;
                innerPullWithOuter += innerToOuter * outerPull / outerWeight;
            }

            double determinaningFactor = airWeight * innerWeightWithOuter - airToInner * airToInner;
            if (determinaningFactor <= 0) return;

            airTemp = (airPull * innerWeightWithOuter + airToInner * innerPullWithOuter) / determinaningFactor;
            innerTemp = (innerPullWithOuter * airWeight + airToInner * airPull) / determinaningFactor;
            outerTemp = outerWeight > 0 ? (outerPull + innerToOuter * innerTemp) / outerWeight : innerTemp;
        }

        public void MaybeEndSim()
        {
            bool keep = DynamicTemperature.dtManager.GetCurrentSpaceName() == Name
                || DynamicTemperature.dtManager.HasRegisteredHeaters(this)
                || TrackedHeatSources.Count > 0
                || GetOpenArea() > 0
                || HasStoredWarmth();

            if (keep)
            {
                FramesToCull = 60;
                return;
            }

            if (FramesToCull > 0)
            {
                FramesToCull -= 1;
                return;
            }
            DynamicTemperature.dtManager.RemoveIrrelevantSpace(this);
            Destroy(this.gameObject);
        }

        private bool HasStoredWarmth()
        {
            BuildingModel? model = Profile?.Model;
            if (model is null) return false;
            GetEquilibrium(model, GetOpeningConductance(model), out double restingAir, out double restingInner, out double restingOuter);
            return airTemperature - restingAir > ThermalConstants.CULL_THRESHOLD
                || innerWallTemperature - restingInner > ThermalConstants.CULL_THRESHOLD
                || outerWallTemperature - restingOuter > ThermalConstants.CULL_THRESHOLD;
        }



        // The player is inside this space when it's the manager's current space.
        private bool IsPlayerInside()
        {
            return DynamicTemperature.dtManager.GetCurrentSpace() == this;
        }

        // Body heat, plus the burning flare, lamp, torch or match in the player's hands (if any).
        private static float GetPlayerHeatPower()
        {
            float power = HeatSourceValues.PLAYER_POWER;

            GearItem? gi = GameManager.GetPlayerManagerComponent().m_ItemInHands;
            if (gi is null) return power;

            if (gi.m_FlareItem is not null)
            {
                if (gi.m_FlareItem.IsBurning()) power += HeatSourceValues.FLARE_POWER;
            }
            else if (gi.m_KeroseneLampItem is not null)
            {
                if (gi.m_KeroseneLampItem.IsOn()) power += HeatSourceValues.LAMP_POWER;
            }
            else if (gi.m_TorchItem is not null)
            {
                if (gi.m_TorchItem.IsBurning()) power += HeatSourceValues.TORCH_POWER;
            }
            else if (gi.m_MatchesItem is not null)
            {
                if (gi.m_MatchesItem.IsBurning()) power += HeatSourceValues.MATCH_POWER;
            }

            return power;
        }

        public void AddTrackedHeatSource(string type, string pdid, float power, float seconds)
        {
            TrackedHeatSources.Add(new TrackedHeatSource(type, pdid, power, seconds));
        }

        public void RemoveTrackedHeatSources()
        {
            if (DynamicTemperature.fireOverhaulInstalled)
            {
                foreach (TrackedHeatSource source in TrackedHeatSources)
                    DynamicTempManager.FireOverhaulInternal.StopTracking(source.PDID);
            }
            TrackedHeatSources.Clear();
        }

        public List<TrackedHeatSource> GetTrackedHeatSources()
        {
            return TrackedHeatSources;
        }

        //SEAMLESS INTERIORS COMPATIBILITY
      
        // Registers windows and doors as closed, by id with their area (m²). Windows and doors it already knows keep their state.
        public void LoadSeamlessAreas(Dictionary<string, float> windowsDoors)
        {
            foreach (KeyValuePair<string, float> entry in windowsDoors)
            {
                if (FindOpening(entry.Key) is null) seamlessSurfaces.Add(new OpenSurface(entry.Key, false, entry.Value));
            }
        }

        // Opens or closes a window or door. Unknown ids are added with the given area (m²), so registering first is optional.
        public void OpenOrCloseArea(string id, bool open, float area) 
        {
            OpenSurface? surface = FindOpening(id);
            if (surface is null) seamlessSurfaces.Add(new OpenSurface(id, open, area));
            else surface.open = open;
        }

        // Total area of open openings, m².
        public float GetOpenArea()
        {
            float area = 0f;
            foreach (OpenSurface surface in seamlessSurfaces)
            {
                if (surface.open) area += surface.area;
            }
            return area;
        }

        private OpenSurface? FindOpening(string id)
        {
            foreach (OpenSurface surface in seamlessSurfaces)
            {
                if (surface.id == id) return surface;
            }
            return null;
        }
    }
}
