namespace DynamicTemperature.Utilities
{
    public class TrackedHeatSource
    {
        public string Type = "FIRE";
        public string PDID = "";
        public float Power = 0;
        public float Seconds = 0;

        public TrackedHeatSource() { }

        public TrackedHeatSource(string type, string pdid, float power, float seconds)
        {
            Type = type;
            PDID = pdid;
            Power = power;
            Seconds = seconds;
        }
    }
}
