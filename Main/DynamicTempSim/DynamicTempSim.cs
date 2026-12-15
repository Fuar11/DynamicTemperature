using Il2Cpp;
using MelonLoader;
using UnityEngine;
using DynamicTemperature.Utilities;

namespace DynamicTemperature
{
    [RegisterTypeInIl2Cpp]
    public class WarmingWalls : MonoBehaviour
    {
        public string Name = "";
        public InteriorSpaceConfig? Profile;
        public double StoredHeat;
        public bool TrackedLastAurora = false;

        private int FramesToCull = 60;
        private List<ShadowHeater> ShadowHeaters = new List<ShadowHeater>();

        public void LoadData(WarmingWallsProxy dataToLoad)
        {
            Name = dataToLoad.Name;
            StoredHeat = dataToLoad.storedHeat;
            ShadowHeaters = dataToLoad.shadowHeaters;
            TrackedLastAurora = dataToLoad.TrackedLastAurora;
            Profile = DynamicTemperature.LoadSceneConfig(dataToLoad.ProfileName);
        }
        public WarmingWallsProxy SaveData()
        {
            SaveManager sm = DynamicTemperature.saveManager;
            WarmingWallsProxy? dataToSave = new WarmingWallsProxy();

            dataToSave.Name = Name;
            dataToSave.storedHeat = StoredHeat;
            dataToSave.shadowHeaters = ShadowHeaters;
            dataToSave.TrackedLastAurora = TrackedLastAurora;
            dataToSave.ProfileName = Profile is null ? "default" : Profile.Name;

            return dataToSave;
        }

        public void Heat(float rawHeat, float time = 0)
        {
            float heat = rawHeat * DynamicTemperature.settings.HeatGainCoefficient;
            if (Profile is null) return;
            TimeOfDay tod = GameManager.GetTimeOfDayComponent();
            float numSecondsDelta = time != 0 ? time : tod.GetTODSeconds(Time.deltaTime);
            StoredHeat += heat * numSecondsDelta;
        }

        public void AuroraHeat(float time = 0)
        {
            if (Profile is null) return;
            float heat = Profile.AuroraPower;
            if (DynamicTemperature.settings.UseAuroraHeaters) heat += Profile.AuroraHeaterPower;
            Heat(heat, time);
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
            TimeOfDay tod = GameManager.GetTimeOfDayComponent();
            StoredHeat -= 10 * numSecondsDelta;
            StoredHeat -= Profile.GetUValue() * Profile.Square * deltaTemperature * numSecondsDelta;

            float windowLoss = tod.IsDay() ? InteriorSpaceConfig.WINDOW_LOSS_DAY : InteriorSpaceConfig.WINDOW_LOSS_NIGHT;
            StoredHeat -= windowLoss * Profile.WindowSquare * deltaTemperature * numSecondsDelta * DynamicTemperature.settings.HeatLossCoefficient;
        }

        public void AirHeatLoss(float numSecondsDelta, float deltaTemperature)
        {
            if (Profile is null) return;

            float hoursPassed = numSecondsDelta / 3600;

            double airToLeave = Profile.AirChangesPerHour * Profile.AirVolume * InteriorSpaceConfig.AIR.Density * hoursPassed;
            StoredHeat -= airToLeave * InteriorSpaceConfig.AIR.HeatCapacity * deltaTemperature * DynamicTemperature.settings.HeatLossCoefficient;
        }

        public void MaybeCull()
        {
            if (DynamicTemperature.spaceManager.GetCurrentSpaceName() == Name || DynamicTemperature.spaceManager.HasRegisteredHeaters(this) || StoredHeat > 1000)
            {
                FramesToCull = 60;
                return;
            }

            if (FramesToCull > 0)
            {
                FramesToCull -= 1;
                return;
            }
            DynamicTemperature.spaceManager.RemoveIrrelevantSpace(this);
            Destroy(this.gameObject);
        }

        public void Update()
        {
            float totalHeatPower = 0;
            TimeOfDay tod = GameManager.GetTimeOfDayComponent();
            float numSecondsDelta = tod.GetTODSeconds(Time.deltaTime);

            List<ShadowHeater> killList = new List<ShadowHeater>();

            foreach (ShadowHeater sh in ShadowHeaters)
            {
                totalHeatPower += sh.Power;
                if (sh.Seconds == float.PositiveInfinity) continue;

                sh.Seconds -= numSecondsDelta;
                if (sh.Seconds < 0)
                {
                    DynamicTemperature.spaceManager.UnregisterHeater(sh.PDID);
                    killList.Add(sh);
                }
            }

            foreach (ShadowHeater sh in killList)
            {
                ShadowHeaters.Remove(sh);
            }

            if (totalHeatPower > 0) Heat(totalHeatPower);

            HeatLoss();
            MaybeCull();
        }

        public float GetDeltaTemperature()
        {
            if (Profile is null) return 0;
            if (StoredHeat < 0) return 0;
            return (float)(StoredHeat / (Profile.GetMass() * Profile.HeatCapacity * 1000));
        }

        public void AddShadowHeater(string type, string pdid, float power, float seconds)
        {
            ShadowHeaters.Add(new ShadowHeater(type, pdid, power, seconds));
        }

        public void RemoveShadowHeaters()
        {
            ShadowHeaters.Clear();
        }

        public List<ShadowHeater> GetShadowHeaters()
        {
            return ShadowHeaters;
        }

        public InteriorSpaceConfig GetProfile()
        {
            if (Profile is null) Profile = new InteriorSpaceConfig();
            return Profile;
        }

        public void OnCreate()
        {
            if (TrackedLastAurora || DynamicTemperature.spaceManager.AuroraManager is null) return;

            float timePassedSinceAurora = DynamicTemperature.spaceManager.AuroraManager.GetSecondsSinceLastAuroraStarted();
            if (timePassedSinceAurora == float.PositiveInfinity) return;

            float auroraDuration = DynamicTemperature.spaceManager.AuroraManager.GetLastAuroraLength();
            if (auroraDuration == 0) return;

            AuroraHeat(auroraDuration);
            HeatLoss(timePassedSinceAurora);
            TrackedLastAurora = true;
        }
    }
}
