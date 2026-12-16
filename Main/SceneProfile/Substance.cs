using UnityEngine;
namespace DynamicTemperature
{
    // Physical properties of a material.
    public class Substance
    {
        public readonly float Conductivity;      // W/(m·K)
        public readonly float Density;           // g/cm³ (x1000 for kg/m³)
        public readonly float SpecificHeat;      // kJ/(kg·K) (x1000 for J/(kg·K))
        public readonly float DefaultThickness;  // typical wall thickness, m

        public Substance(float conductivity, float density, float specificHeat, float defaultThickness)
        {
            Conductivity = conductivity;
            Density = density;
            SpecificHeat = specificHeat;
            DefaultThickness = defaultThickness;
        }

        // Density in kg/m³
        public float GetDensitySI()
        {
            return Density * 1000f;
        }

        // Specific heat capacity in J/(kg·K) 
        public float GetSpecificHeatSI()
        {
            return SpecificHeat * 1000f;
        }
        
        public float GetActiveDepth()
        {
            float spreadRate = Conductivity / (GetDensitySI() * GetSpecificHeatSI());  // m²/s
            return Mathf.Sqrt(spreadRate * ThermalConstants.ACTIVE_DEPTH_PERIOD / Mathf.PI);
        }

    }
}
