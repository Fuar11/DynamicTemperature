using DynamicTemperature.Utilities;

namespace DynamicTemperature
{
    public class DynamicTempSimProxy
    {
        public string Name = "";
        public double airTemperature = 0;    // °C
        public double innerWallTemperature = 0;  // °C
        public double outerWallTemperature = 0;  // °C
        public List<TrackedHeatSource> trackedHeatSources = new List<TrackedHeatSource>();

        public List<OpenSurface> seamlessSurfaces = new List<OpenSurface>();
        public string ProfileName = "default";
    }
}
