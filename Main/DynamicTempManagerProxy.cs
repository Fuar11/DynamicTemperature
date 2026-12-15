namespace DynamicTemperature
{
    internal class DynamicTempManagerProxy
    {
        public string? CurrentSpace;
        public Dictionary<string, DynamicTempSimProxy> TrackedSpaces = new Dictionary<string, DynamicTempSimProxy>();
        public Dictionary<string, string> RegisteredFires = new Dictionary<string, string>();
    }
}
