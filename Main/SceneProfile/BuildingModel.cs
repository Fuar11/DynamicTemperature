using UnityEngine;

namespace DynamicTemperature
{
    // The physics view of a building, worked out once from its SceneProfile when the profile loads.
    // SceneProfile is what you write; BuildingModel is what it means physically; DynamicTempSim runs it.
    //
    // Measurements: Width is the side the roof slopes across, the ridge runs along Length,
    // WallHeight is floor to where the roof starts, RoofHeight is the rise from there to the ridge.
    public class BuildingModel
    {
        //Geometry

        public readonly float FloorArea;  // m²
        public readonly float WallArea;   // m², walls minus windows
        public readonly float RoofArea;   // m², the roof, or the flat ceiling when there's an attic
        public readonly float AirVolume;  // m³, heated air (includes the space under the roof unless there's an attic)

        //Physical

        public readonly Surface Walls;
        public readonly Surface Roof;   // roof, or attic ceiling
        public readonly Surface Floor;

        //Totals

        public readonly float AirCapacity;            // J/°C to warm the air node by 1 °C
        public readonly float MassCapacity;           // J/°C to warm the mass node by 1 °C (surfaces + contents)
        public readonly float ConvectionConductance;  // W/°C between air and mass
        public readonly float DraftConductance;       // W/°C from air to outdoor air (drafts)
        public readonly float WindowConductance;      // W/°C from air to outdoor air (windows)
        public readonly float OutdoorConductance;     // W/°C from mass to outdoor air (surfaces exposed to air)
        public readonly float GroundConductance;      // W/°C from mass to the ground

        private readonly string name;

        public BuildingModel(SceneProfile profile)
        {
            name = profile.Name;

            float width = profile.Width;
            float length = profile.Length;
            float wallHeight = profile.WallHeight;
            float roofHeight = profile.RoofHeight;

            // Roof shape: roof area, extra wall area (end triangles etc...)

            float sideWallArea = 2f * (width + length) * wallHeight;  // the four walls, before windows
            float endWallArea = 0f;
            float roofArea;
            float roofVolume = 0f;

            switch (profile.Roof)
            {
                case RoofType.Gable:
                    roofArea = 2f * SlopeLength(width / 2f, roofHeight) * length;
                    endWallArea = width * roofHeight;
                    roofVolume = 0.5f * width * roofHeight * length;
                    break;

                case RoofType.Hip:
                {
                    // Same pitch on all four sides, set by the shorter side.
                    float shortSide = Mathf.Min(width, length);
                    float longSide = Mathf.Max(width, length);
                    float run = shortSide / 2f;
                    roofArea = run > 0f ? width * length * SlopeLength(run, roofHeight) / run : width * length;
                    roofVolume = roofHeight * shortSide * (3f * longSide - shortSide) / 6f;
                    break;
                }

                case RoofType.Shed:
                    roofArea = SlopeLength(width, roofHeight) * length;
                    endWallArea = width * roofHeight + length * roofHeight; 
                    roofVolume = 0.5f * width * roofHeight * length;
                    break;

                case RoofType.AFrame:
                    // The roof comes down to the floor, so there are no side walls.
                    sideWallArea = 0f;
                    wallHeight = 0f;
                    roofArea = 2f * SlopeLength(width / 2f, roofHeight) * length;
                    endWallArea = width * roofHeight;
                    roofVolume = 0.5f * width * roofHeight * length;
                    break;

                case RoofType.Quonset:
                {
                    // Half-cylinder: the curved shell is both walls and roof. WallHeight and RoofHeight are ignored.
                    float radius = width / 2f;
                    sideWallArea = 0f;
                    wallHeight = 0f;
                    roofArea = Mathf.PI * radius * length;          //curved 
                    endWallArea = Mathf.PI * radius * radius;       //two semicircle ends
                    roofVolume = 0.5f * Mathf.PI * radius * radius * length;
                    break;
                }

                default:  // Flat
                    roofArea = width * length;
                    break;
            }

            //Only relevant for sloped roofs with walls. ignored for Flat, A-frame and Quonset.
            bool attic = profile.Attic
                && (profile.Roof == RoofType.Gable || profile.Roof == RoofType.Hip || profile.Roof == RoofType.Shed);
            if (attic)
            {
                roofArea = width * length;
                endWallArea = 0f;
                roofVolume = 0f;
            }

            FloorArea = width * length;
            WallArea = Mathf.Max(0f, sideWallArea + endWallArea - profile.WindowSquare);
            RoofArea = roofArea;
            AirVolume = FloorArea * wallHeight + roofVolume;

            // Surfaces

            Substance shellMaterial = new Substance(profile.Conductivity, profile.Density, profile.SpecificHeat, profile.Thickness, profile.Material.LeakageRate);
            bool underground = profile.Floor == FloorType.Underground;
            bool roofUnderground = profile.Roof == RoofType.Bunker;

            Walls = new Surface(
                shellMaterial, WallArea, profile.Thickness,
                profile.InsulationRValue + (underground ? ThermalConstants.WALL_GROUND_R : 0f),
                !underground);  // underground walls lose heat to the surrounding ground

            Roof = new Surface(
                shellMaterial, RoofArea, profile.Thickness,
                profile.InsulationRValue + (attic ? ThermalConstants.ATTIC_R : 0f) + (roofUnderground ? ThermalConstants.WALL_GROUND_R : 0f),
                !roofUnderground);  // underground roofs lose heat to the surrounding ground

            Floor = CreateFloor(profile.Floor, FloorArea);

            // Totals

            float interiorArea = 0f;
            float massCapacity = ThermalConstants.CONTENTS_HEAT_CAPACITY * FloorArea;
            float outdoorConductance = 0f;
            float groundConductance = 0f;
            float structuralSurfaceHeatLoss = 0f;

            foreach (Surface surface in new[] { Walls, Roof, Floor })
            {
                interiorArea += surface.area;
                massCapacity += surface.GetHeatCapacity();

                if (surface.exposedToAir)
                { 
                    outdoorConductance += surface.GetSurfaceConductance();
                    structuralSurfaceHeatLoss += (surface.area * surface.material.LeakageRate);
                }
                else groundConductance += surface.GetSurfaceConductance();
            }

            float structuralIntegrityHeatLoss = profile.AirChangesPerHour * AirVolume;



            AirCapacity = AirVolume * ThermalConstants.AIR_VOLUMETRIC_HEAT_CAPACITY;
            MassCapacity = massCapacity;
            ConvectionConductance = ThermalConstants.CONVECTION_COEFFICIENT * interiorArea;
            DraftConductance = (structuralSurfaceHeatLoss + structuralIntegrityHeatLoss) * ThermalConstants.AIR_VOLUMETRIC_HEAT_CAPACITY / 3600f;
            WindowConductance = ThermalConstants.WINDOW_LOSS * profile.WindowSquare;
            OutdoorConductance = outdoorConductance;
            GroundConductance = groundConductance;
        }

        private static Surface CreateFloor(FloorType floorType, float floorArea)
        {
            switch (floorType)
            {
                case FloorType.Raised:
                    // Wood floor over a crawlspace, losing heat to outdoor air through the gap.
                    return new Surface(SceneProfile.WOOD, floorArea, ThermalConstants.RAISED_FLOOR_THICKNESS, ThermalConstants.CRAWLSPACE_R, true);

                default:  // Slab, Underground
                    // Concrete floor on the ground, losing heat into the soil.
                    return new Surface(SceneProfile.CONCRETE, floorArea, ThermalConstants.SLAB_FLOOR_THICKNESS, ThermalConstants.GROUND_R, false);
            }
        }

        private static float SlopeLength(float run, float rise)
        {
            return Mathf.Sqrt(run * run + rise * rise);
        }

        public string toString()
        {
            float shellConductance = OutdoorConductance + GroundConductance;
            float massHours = shellConductance > 0f ? MassCapacity / shellConductance / 3600f : 0f;
            float airMinutes = ConvectionConductance > 0f ? AirCapacity / ConvectionConductance / 60f : 0f;

            return $"[BuildingModel] {name}\n" +
                   $"  geometry: floor {FloorArea:0.#} m², walls {WallArea:0.#} m², roof/ceiling {RoofArea:0.#} m², air {AirVolume:0.#} m³\n" +
                   $"  capacity: air {AirCapacity / 1000f:0.#} kJ/°C, mass {MassCapacity / 1000000f:0.00} MJ/°C\n" +
                   $"  W/°C: convection {ConvectionConductance:0}, drafts {DraftConductance:0.#}, windows {WindowConductance:0.#}, " +
                   $"shell->outdoor {OutdoorConductance:0.#}, shell->ground {GroundConductance:0.#}\n" +
                   $"  timescales: air follows mass in ~{airMinutes:0.#} min, mass cools in ~{massHours:0.#} h";
        }
    }
}
