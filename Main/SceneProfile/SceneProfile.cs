namespace DynamicTemperature
{
    public class SceneProfile
    {

        // Material presets
        public static readonly Substance WOOD      = new Substance(0.15f,  0.52f,     1.70f,     0.15f, 0.7f);
        public static readonly Substance CONCRETE  = new Substance(1.51f,  2.00f,     0.88f,     0.3f, 0.1f);
        public static readonly Substance STEEL     = new Substance(50f,    7.80f,     0.47f,     0.002f, 0.005f);
        public static readonly Substance ALUMINIUM = new Substance(200f,   2.69f,     0.89f,     0.002f, 0.01f);
        public static readonly Substance GRANITE   = new Substance(2.4f,   2.60f,     0.79f,     1f, 0f);
        public static readonly Substance BRICK     = new Substance(0.7f,   1.90f,     0.80f,     0.25f, 0.3f);


        // Profile fields (JSON)

        public string Name = "default";  // must match the file name

        // Interior dimensions, in metres.
        public float Width = 6f;
        public float Length = 6f;
        public float WallHeight = 2.5f;  // floor to where the roof starts
        public float RoofHeight = 0f;  // rise from the top of the walls to the ridge

        // Tags select the presets above
        public string MaterialTag = "WOOD";
        public string FloorTag = "SLAB";
        public string RoofTag = "FLAT";


        // true: flat ceiling with a cold attic above. Heat stops at the ceiling.
        // false: open/vaulted to the roof. The space under the roof is heated.
        public bool Attic = false;

        // Optional overrides. 0 means "use the material's value"
        public float Conductivity = 0;
        public float Density = 0;
        public float SpecificHeat = 0;
        public float Thickness = 0; //thickness of the walls in metres

        public float AirChangesPerHour = 0;  // drafts or exposed structural holes or gaps that let air out

        public float InsulationRValue = 0;  // extra R-value added to the walls
        public float WindowSquare = 6.8f;   // total window area, m²
        public float DeltaTemperature = 0f; // flat offset from outdoor air, °C (underground spaces)
        public float AuroraPower = 0f;        // power from electronics while an aurora is active
        public float AuroraHeaterPower = 0f;  // power from heaters during an aurora, if UseAuroraHeaters is on

        // Presets resolved from the tags
        public Substance Material = WOOD;
        public FloorType Floor = FloorType.Slab;
        public RoofType Roof = RoofType.Flat;

        // The physics model of this profile
        public BuildingModel? Model;

        // Setup 

        // Resolves MaterialTag, FloorTag and RoofTag to presets. Unknown tags keep the defaults.
        public void ResolveTags()
        {
            switch (MaterialTag)
            {
                case "WOOD":      Material = WOOD;      break;
                case "CONCRETE":  Material = CONCRETE;  break;
                case "STEEL":     Material = STEEL;     break;
                case "ALUMINIUM": Material = ALUMINIUM; break;
                case "GRANITE":   Material = GRANITE;   break;
                case "BRICK":     Material = BRICK;     break;
            }

            switch (FloorTag)
            {
                case "SLAB":        Floor = FloorType.Slab;        break;
                case "RAISED":      Floor = FloorType.Raised;      break;
                case "UNDERGROUND": Floor = FloorType.Underground; break;
            }

            switch (RoofTag)
            {
                case "FLAT":    Roof = RoofType.Flat;    break;
                case "GABLE":   Roof = RoofType.Gable;   break;
                case "HIP":     Roof = RoofType.Hip;     break;
                case "SHED":    Roof = RoofType.Shed;    break;
                case "AFRAME":  Roof = RoofType.AFrame;  break;
                case "QUONSET": Roof = RoofType.Quonset; break;
                case "BUNKER":  Roof = RoofType.Bunker;  break;
            }
        }

        // Fills every override still at 0 from the selected material.
        public void TransferProperties()
        {
            if (Conductivity == 0) Conductivity = Material.Conductivity;
            if (Density == 0)      Density = Material.Density;
            if (SpecificHeat == 0) SpecificHeat = Material.SpecificHeat;
            if (Thickness == 0)    Thickness = Material.DefaultThickness;
        }
    }
}
