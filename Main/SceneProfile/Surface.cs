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

        // A surface is split into two layers;
        //   inner: the side facing the inside of the room, as deep as heat soaks in over ACTIVE_DEPTH_PERIOD. Warms within hours.
        //   outer: the rest of the wall's thickness, heat conducts out to the outdoor air or ground. Warms and cools over days.
        // Thin surfaces are all inner layer and have no outer layer.

        // Thickness of the inner layer, m.
        public float GetInnerThickness()
        {
            return Mathf.Min(thickness, material.GetActiveDepth());
        }

        // Thickness of the outer layer, m. 0 for thin surfaces.
        public float GetOuterThickness()
        {
            return thickness - GetInnerThickness();
        }

        public bool HasOuterLayer()
        {
            return GetOuterThickness() > 0f;
        }

        // Heat needed to warm the inner layer by 1 °C
        public float GetInnerHeatCapacity()
        {
            return area * GetInnerThickness() * material.GetDensitySI() * material.GetSpecificHeatSI();
        }

        // Heat needed to warm the outer layer by 1 °C
        public float GetOuterHeatCapacity()
        {
            return area * GetOuterThickness() * material.GetDensitySI() * material.GetSpecificHeatSI();
        }

        // Watts flowing between the inner and outer layers
        // Through the material from the middle of one layer to the middle of the other (half the full thickness).
        public float GetInnerToOuterConductance()
        {
            if (!HasOuterLayer()) return 0f;
            return area / (thickness / 2f / material.Conductivity);
        }

        // Watts flowing from the outermost layer to the far side (outdoor air or ground)
        // From the middle of that layer, through the rest of the material, insulation, ground, snow, etc...
        public float GetOutsideConductance()
        {
            float fromMiddle = HasOuterLayer() ? GetOuterThickness() / 2f : GetInnerThickness() / 2f;
            float r = fromMiddle / material.Conductivity + extraInsulation + (exposedToAir ? ThermalConstants.SURFACE_FILM_R_OUT : 0f);
            return area / r;
        }
    }
}
