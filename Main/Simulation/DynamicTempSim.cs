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
        // The two nodes of the building (see BuildingModel). The game temperature is their average.
        public double airTemperature;   // °C, temperature of the air/volume of a space, warms quickly via convection.
        public double massTemperature;  // °C, temperature of the physical mass in a space; walls, roof, floor and contents, warms and cools slowly via conduction.

        private double pendingHeat;  // J added by heat sources since the last step

        private int FramesToCull = 60;
        private List<TrackedHeatSource> TrackedHeatSources = new List<TrackedHeatSource>();

        public void LoadData(DynamicTempSimProxy dataToLoad)
        {
            Name = dataToLoad.Name;
            airTemperature = dataToLoad.airTemperature;
            massTemperature = dataToLoad.massTemperature;
            TrackedHeatSources = dataToLoad.trackedHeatSources;
            Profile = DynamicTemperature.LoadSceneProfile(dataToLoad.ProfileName);
            if (!dataToLoad.hasTemperatures) ResetToEquilibrium();
        }
        public DynamicTempSimProxy SaveData()
        {
            SaveManager sm = DynamicTemperature.saveManager;
            DynamicTempSimProxy? dataToSave = new DynamicTempSimProxy();

            dataToSave.Name = Name;
            dataToSave.airTemperature = airTemperature;
            dataToSave.massTemperature = massTemperature;
            dataToSave.hasTemperatures = true;
            dataToSave.trackedHeatSources = TrackedHeatSources;
            dataToSave.ProfileName = Profile is null ? "default" : Profile.Name;

            return dataToSave;
        }

        // Adds a heat source's output (W) for this frame. Called every frame by each active source;
        // the heat goes into the air at the next step. time overrides the frame's game seconds.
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

        public float GetTemperature()
        {
            return (float)((airTemperature + massTemperature) / 2.0);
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

            for (int i = 0; i < steps; i++)
            {
                CalculateTemperatures(model, stepSeconds, power, outdoorTemp, ref airTemperature, ref massTemperature);
            }
        }

        public void ResetToEquilibrium()
        {
            BuildingModel? model = Profile?.Model;
            if (model is null) return;
            GetEquilibrium(model, out airTemperature, out massTemperature);
            pendingHeat = 0;
        }

        // Where the air and mass settle with no heat sources: an infinitely long step with no power.
        private static void GetEquilibrium(BuildingModel model, out double airTemp, out double massTemp)
        {
            airTemp = 0;
            massTemp = 0;

            CalculateTemperatures(model, double.PositiveInfinity, 0, DynamicTemperature.GetOutdoorTargetTemperature(), ref airTemp, ref massTemp);
        }

        // Backward-Euler step. finds the air and mass temperatures at the end of the step.
        // Each new temperature is a weighted average of everything pulling against it.
        // Its old temperature (weighted by its inertia), the other temperature holding mass, outdoor temperature, the ground and heat sources.
        // The air and mass pull on each other, so both are solved together.
        private static void CalculateTemperatures(BuildingModel model, double stepSeconds, double power, double outdoorTemp,
            ref double airTemp, ref double massTemp)
        {
            double lossCoefficient = DynamicTemperature.settings.HeatLossCoefficient;
            double groundTemp = ThermalConstants.GROUND_TEMPERATURE;

            // How strongly each pair is linked, W/°C.
            double airToMass     = model.ConvectionConductance;
            double airToOutdoor  = (model.DraftConductance + model.WindowConductance) * lossCoefficient;
            double massToOutdoor = model.OutdoorConductance * lossCoefficient;
            double massToGround  = model.GroundConductance * lossCoefficient;

            // How strongly each piece holds onto it's energy
            double airInertia  = model.AirCapacity / stepSeconds;
            double massInertia = model.MassCapacity / stepSeconds;

            // Total weight on each piece's new temperature
            double airWeight  = airInertia + airToMass + airToOutdoor;
            double massWeight = massInertia + airToMass + massToOutdoor + massToGround;

            double airPull  = airInertia * airTemp + power + airToOutdoor * outdoorTemp;
            double massPull = massInertia * massTemp + massToOutdoor * outdoorTemp + massToGround * groundTemp;

            // Solve the two weighted averages together
            double value = airWeight * massWeight - airToMass * airToMass;
            if (value <= 0) return;

            airTemp  = (airPull * massWeight + airToMass * massPull) / value;
            massTemp = (massPull * airWeight + airToMass * airPull) / value;
        }

        public void MaybeEndSim()
        {
            bool keep = DynamicTemperature.dtManager.GetCurrentSpaceName() == Name
                || DynamicTemperature.dtManager.HasRegisteredHeaters(this)
                || TrackedHeatSources.Count > 0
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
            GetEquilibrium(model, out double restingAir, out double restingMass);
            return airTemperature - restingAir > ThermalConstants.CULL_THRESHOLD
                || massTemperature - restingMass > ThermalConstants.CULL_THRESHOLD;
        }

        public void Update()
        {
            float totalHeatPower = 0;
            TimeOfDay tod = GameManager.GetTimeOfDayComponent();
            float numSecondsDelta = tod.GetTODSeconds(Time.deltaTime);

            List<TrackedHeatSource> killList = new List<TrackedHeatSource>();

            foreach (TrackedHeatSource source in TrackedHeatSources)
            {
                totalHeatPower += source.Power;
                if (source.Seconds == float.PositiveInfinity) continue;

                source.Seconds -= numSecondsDelta;
                if (source.Seconds < 0)
                {
                    DynamicTemperature.dtManager.UnregisterHeater(source.PDID);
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
            TrackedHeatSources.Clear();
        }

        public List<TrackedHeatSource> GetTrackedHeatSources()
        {
            return TrackedHeatSources;
        }

        public SceneProfile GetProfile()
        {
            if (Profile is null) Profile = new SceneProfile();
            return Profile;
        }
    }
}
