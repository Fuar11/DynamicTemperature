using DynamicTemperature.Utilities;

namespace DynamicTemperature
{
    public class DynamicTempSimProxy
    {
        public string Name = "";
        public double airTemperature = 0;   // °C
        public double massTemperature = 0;  // °C
        public bool hasTemperatures = false;  // false in saves from before the two-node sim: start those at equilibrium
        public List<TrackedHeatSource> trackedHeatSources = new List<TrackedHeatSource>();
        public string ProfileName = "default";
    }
}
