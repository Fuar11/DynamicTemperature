namespace DynamicTemperature
{
    // Physical properties of a material.
    public class Substance
    {
        public readonly float Conductivity;      // W/(m·K)
        public readonly float Density;           // g/cm³ (x1000 for kg/m³)
        public readonly float HeatCapacity;      // kJ/(kg·K) (x1000 for J/(kg·K))
        public readonly float DefaultThickness;  // typical wall thickness, m

        public Substance(float conductivity, float density, float heatCapacity, float defaultThickness)
        {
            Conductivity = conductivity;
            Density = density;
            HeatCapacity = heatCapacity;
            DefaultThickness = defaultThickness;
        }
    }
}
