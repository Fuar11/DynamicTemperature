using ModSettings;

namespace DynamicTemperature.Utilities
{
    internal class Settings : JsonModSettings
    {
        [Name("Heat Gain Coefficient")]
        [Description("The higher it is the more effective heat sources will be")]
        [Slider(0.1f, 10f)]
        public float HeatGainCoefficient = 1;

        [Name("Heat Loss Coefficient")]
        [Description("The higher it is the faster shelters will cool down")]
        [Slider(0.1f, 1f)]
        public float HeatLossCoefficient = 0.5f;

        [Name("Aurora powers electric heaters")]
        [Description("If enabled, some large industrial buildings will have their internal heating systems turned on during auroras")]
        public bool UseAuroraHeaters = true;
    }
}
