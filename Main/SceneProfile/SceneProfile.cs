namespace DynamicTemperature
{
    // Physical description of one interior space, loaded from Mods/DynamicTemperature/scene_<Name>.json.
    // Public instance fields are the JSON keys, so renaming one breaks existing profile files.
    // Building blocks (Substance, Surface, FloorType, RoofType) are in their own files in this folder.
    public class SceneProfile
    {
        // ---------------------------------------------------------------------
        // Presets
        // ---------------------------------------------------------------------

        // Material presets, picked by MaterialTag.            k       density    heat cap.  thickness
        public static readonly Substance AIR       = new Substance(0.022f, 0.001293f, 1.007f,    0f, 100f);
        public static readonly Substance WOOD      = new Substance(0.15f,  0.52f,     1.70f,     0.15f, 0.7f);
        public static readonly Substance CONCRETE  = new Substance(1.51f,  2.00f,     0.88f,     0.3f, 0.1f);
        public static readonly Substance STEEL     = new Substance(50f,    7.80f,     0.47f,     0.002f, 0.005f);
        public static readonly Substance ALUMINIUM = new Substance(200f,   2.69f,     0.89f,     0.002f, 0.01f);
        public static readonly Substance GRANITE   = new Substance(2.4f,   2.60f,     0.79f,     1f, 0f);
        public static readonly Substance BRICK     = new Substance(0.7f,   1.90f,     0.80f,     0.25f, 0.3f);

        // Physics constants (window loss, surface films etc.) are in ThermalConstants.


        // ---------------------------------------------------------------------
        // Profile fields (JSON)
        // ---------------------------------------------------------------------

        public string Name = "default";  // must match the file name: scene_<Name>.json

        // Interior dimensions, in metres.
        public float Width = 6f;
        public float Length = 6f;
        public float WallHeight = 2.5f;  // floor to where the roof starts
        public float RoofHeight = 0f;  // rise from the top of the walls to the ridge

        // Tags select the presets above
        public string MaterialTag = "WOOD";
        public string FloorTag = "SLAB";
        public string RoofTag = "FLAT";


        // true: flat ceiling with a cold attic above. Heated volume stops at the ceiling.
        // false: open/vaulted to the roof. The space under the roof is heated.
        public bool Attic = false;

        // Optional overrides. 0 means "use the material's value"
        public float Conductivity = 0;
        public float Density = 0;
        public float SpecificHeat = 0;
        public float Thickness = 0; //thickness of the walls in metres

        public float AirChangesPerHour = 0;  // drafts: how many times per hour the air is replaced

        public float InsulationRValue = 0;  // extra R-value added to the walls, m²·K/W
        public float WindowSquare = 6.8f;   // total window area, m²
        public float DeltaTemperature = 0f; // flat offset from outdoor air, °C (underground spaces)

        public float AuroraPower = 0f;        // W from electronics while an aurora is active
        public float AuroraHeaterPower = 0f;  // W from heaters during an aurora, if UseAuroraHeaters is on

        // Presets resolved from the tags. Not set in JSON. Uses default values here
        public Substance Material = WOOD;
        public FloorType Floor = FloorType.Slab;
        public RoofType Roof = RoofType.Flat;

        // The physics view of this profile, built by DynamicTemperature.LoadSceneProfile. Not set in JSON.
        public BuildingModel? Model;

        // ---------------------------------------------------------------------
        // Setup (called by DynamicTemperature.LoadSceneProfile)
        // ---------------------------------------------------------------------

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

        // ---------------------------------------------------------------------
        // OLD MODEL: everything below is only used by the current (one-node) sim.
        // Remove in pass 2; BuildingModel replaces it.
        // ---------------------------------------------------------------------

        // Floor area, m².
        public float GetFloorArea()
        {
            return Width * Length;
        }

        // Area of the walls, minus windows, m².
        public float GetWallArea()
        {
            float grossWallArea = 2 * (Width + Length) * WallHeight;
            return Math.Max(0f, grossWallArea - WindowSquare);
        }

        // Volume of wall material, m³.
        public float GetWallVolume()
        {
            return GetWallArea() * Thickness;
        }

        // Air volume below the roof, m³.
        public float GetAirVolume()
        {
            return Width * Length * WallHeight;
        }

        // ---------------------------------------------------------------------
        // Derived values
        // ---------------------------------------------------------------------

        // Wall mass, in kg.
        public float GetMass()
        {
            return Density * 1000 * GetWallVolume();
        }

        // Wall thermal resistance, m²·K/W.
        public float GetRValue()
        {
            return Thickness / Conductivity + InsulationRValue + ThermalConstants.SURFACE_FILM_R_IN + ThermalConstants.SURFACE_FILM_R_OUT;
        }

        // Wall heat-loss rate, W/(m²·K).
        public float GetUValue()
        {
            return 1 / GetRValue();
        }
    }
}
