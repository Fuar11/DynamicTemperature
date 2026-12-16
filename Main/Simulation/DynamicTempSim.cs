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
        public double storedMassHeat;
        public float storedAirHeat;

        private int FramesToCull = 60;
        private List<TrackedHeatSource> TrackedHeatSources = new List<TrackedHeatSource>();

        public void LoadData(DynamicTempSimProxy dataToLoad)
        {
            Name = dataToLoad.Name;
            storedMassHeat = dataToLoad.storedMassHeat;
            storedAirHeat = dataToLoad.storedAirHeat;
            TrackedHeatSources = dataToLoad.trackedHeatSources;
            Profile = DynamicTemperature.LoadSceneProfile(dataToLoad.ProfileName);
        }
        public DynamicTempSimProxy SaveData()
        {
            SaveManager sm = DynamicTemperature.saveManager;
            DynamicTempSimProxy? dataToSave = new DynamicTempSimProxy();

            dataToSave.Name = Name;
            dataToSave.storedMassHeat = storedMassHeat;
            dataToSave.storedAirHeat = storedAirHeat;
            dataToSave.trackedHeatSources = TrackedHeatSources;
            dataToSave.ProfileName = Profile is null ? "default" : Profile.Name;

            return dataToSave;
        }

        public void Heat(float rawHeat, float time = 0)
        {
            float heat = rawHeat * DynamicTemperature.settings.HeatGainCoefficient;
            if (Profile is null) return;
            TimeOfDay tod = GameManager.GetTimeOfDayComponent();
            float numSecondsDelta = time != 0 ? time : tod.GetTODSeconds(Time.deltaTime);
            storedMassHeat += heat * numSecondsDelta;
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

        public void HeatLoss(float time = 0)
        {
            if (Profile is null) return;
            TimeOfDay tod = GameManager.GetTimeOfDayComponent();

            float deltaTemperature = this.GetDeltaTemperature();
            float insideTemperature = DynamicTemperature.GetInsideTemperature() - Profile.DeltaTemperature;
            float outsideTemperature = DynamicTemperature.GetOutsideTemperature();
            deltaTemperature += insideTemperature - outsideTemperature;

            float numSecondsDelta = time != 0 ? time : tod.GetTODSeconds(Time.deltaTime);
            
            FabricHeatLoss(numSecondsDelta, deltaTemperature);
            AirHeatLoss(numSecondsDelta, deltaTemperature);
        }

        public void FabricHeatLoss(float numSecondsDelta, float deltaTemperature)
        {
            if (Profile is null) return;
            storedMassHeat -= 10 * numSecondsDelta;
            storedMassHeat -= Profile.GetUValue() * Profile.GetWallArea() * deltaTemperature * numSecondsDelta;

            storedMassHeat -= ThermalConstants.WINDOW_LOSS * Profile.WindowSquare * deltaTemperature * numSecondsDelta * DynamicTemperature.settings.HeatLossCoefficient;
        }

        public void AirHeatLoss(float numSecondsDelta, float deltaTemperature)
        {
            if (Profile is null) return;

            float hoursPassed = numSecondsDelta / 3600;

            float airToLeave = Profile.AirChangesPerHour * Profile.GetAirVolume() * SceneProfile.AIR.Density * hoursPassed;
            storedAirHeat -= airToLeave * SceneProfile.AIR.SpecificHeat * deltaTemperature * DynamicTemperature.settings.HeatLossCoefficient;
        }

        public void MaybeCull()
        {
            if (DynamicTemperature.dtManager.GetCurrentSpaceName() == Name || DynamicTemperature.dtManager.HasRegisteredHeaters(this) || storedMassHeat > 1000)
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

            if (totalHeatPower > 0) Heat(totalHeatPower);

            if (IsPlayerInside()) Heat(GetPlayerHeatPower());

            if (IsAuroraActive()) AuroraHeat();

            HeatLoss();
            MaybeCull();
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

        public float GetDeltaTemperature()
        {
            if (Profile is null) return 0;
            if (storedMassHeat < 0) return 0;
            return (float)(storedMassHeat / (Profile.GetMass() * Profile.SpecificHeat * 1000));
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
