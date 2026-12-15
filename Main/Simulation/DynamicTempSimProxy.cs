using DynamicTemperature.Utilities;

namespace DynamicTemperature
{
    public class DynamicTempSimProxy
    {
        public string Name = "";
        public double storedMassHeat = 0;
        public float storedAirHeat = 0;
        public List<TrackedHeatSource> trackedHeatSources = new List<TrackedHeatSource>();
        public string ProfileName = "default";
    }
}
