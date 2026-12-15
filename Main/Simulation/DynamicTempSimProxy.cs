using DynamicTemperature.Utilities;

namespace DynamicTemperature
{
    public class DynamicTempSimProxy
    {
        public string Name = "";
        public double storedHeat = 0;
        public List<TrackedHeatSource> trackedHeatSources = new List<TrackedHeatSource>();
        public string ProfileName = "default";
    }
}
