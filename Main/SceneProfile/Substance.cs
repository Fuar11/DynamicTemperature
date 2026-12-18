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
        public readonly float LeakageRate; // Amount of heat that escapes through the material via convection
        public Substance(float conductivity, float density, float specificHeat, float defaultThickness, float leakageRate)
        {
            Conductivity = conductivity;
            Density = density;
            SpecificHeat = specificHeat;
            DefaultThickness = defaultThickness;
            LeakageRate = leakageRate;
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
