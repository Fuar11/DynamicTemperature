using UnityEngine;

namespace DynamicTemperature
{
    public class Surface
    {

        public readonly Substance material;
        public readonly float area;

        public readonly float thickness;
        public readonly float extraInsulation;
        public readonly bool exposedToAir;

        public Surface(Substance material, float area, float thickness, float extraInsulation, bool exposedToAir)
        {
            this.material = material;
            this.area = area;
            this.thickness = thickness;
            this.extraInsulation = extraInsulation;
            this.exposedToAir = exposedToAir;
        }

        // Watts leaking through this surface per °C of difference between the two sides, W/°C.
        public float GetSurfaceConductance()
        {
            float r  = thickness / material.Conductivity + extraInsulation + (exposedToAir ? ThermalConstants.SURFACE_FILM_R_OUT : 0);
            return area/r;
        }

        // Heat needed to warm the part of this surface that stores heat by 1 °C, J/°C.
        // Only the inner layer (active depth) stores heat, but never more than the surface is thick.
        public float GetHeatCapacity()
        {
            float depth = Mathf.Min(thickness, material.GetActiveDepth());

            return area * depth * material.GetDensitySI() * material.GetSpecificHeatSI();
        }
    }
}
