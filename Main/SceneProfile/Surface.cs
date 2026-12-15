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
    }
}
