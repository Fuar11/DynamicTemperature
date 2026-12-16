namespace DynamicTemperature
{
    // R-values (resistance) are in m²·K/W: higher means heat gets through more slowly.
    public static class ThermalConstants
    {
        // Surfaces

        // Still air on each face of a wall resists heat flow, whatever the wall is made of.
        public const float SURFACE_FILM_R_IN  = 0.13f;  // inside face
        public const float SURFACE_FILM_R_OUT = 0.04f;  // outside face (only for surfaces exposed to outdoor air)

        // Window heat loss, W/(m²·K). 
        public const float WINDOW_LOSS = 3f;

        // Ground, floors, attic

        public const float GROUND_TEMPERATURE = 0f;  // °C, constant
        public const float GROUND_R      = 1.5f;  // extra resistance of the soil under a solid floor
        public const float WALL_GROUND_R = 1.0f;  // extra resistance of the soil against underground walls
        public const float CRAWLSPACE_R  = 0.2f;  // extra resistance of the air gap under a raised up floor
        public const float ATTIC_R       = 0.3f;  // extra resistance of the attic space and ceiling walls

        public const float SLAB_FLOOR_THICKNESS   = 0.1f;   // m, concrete
        public const float RAISED_FLOOR_THICKNESS = 0.05f;  // m, wood

        // Air (Convective)

        // Heat needed to warm 1 m³ of air by 1 °C, J/(m³·K) (1.25 kg/m³ x 1005 J/(kg·K)).
        public const float AIR_VOLUMETRIC_HEAT_CAPACITY = 1250f;
        public const float DEFAULT_AIR_CHANGES_PER_HOUR = 1f;

        // Mass (Conductive)

        // Heat transfer between the air and interior surfaces (convection + radiation), W/(m²·K).
        // Multiplied by the interior surface area. Main tuning variable for how fast the air follows the mass.
        public const float CONVECTION_COEFFICIENT = 7.7f;

        // Furniture, shelves, objects, etc., J/(K) per m² of floor area.
        public const float CONTENTS_HEAT_CAPACITY = 15000f;

        // Length of the heating cycle used for a material's active depth, s (one day).
        public const float ACTIVE_DEPTH_PERIOD = 86400f;

        // Simulation

        public const float STEP_SIZE = 60f;  // game seconds per sub-step
        public const int   MAX_STEPS = 200;  // sub-steps per frame before steps get longer
    }
}
