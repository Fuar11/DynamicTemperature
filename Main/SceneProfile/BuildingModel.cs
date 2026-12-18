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

        // The sim's three temperatures: the air, the inner layer of every surface (plus contents), and the outer layer.
        //   heat sources -> air <-> inner <-> outer -> outdoor air / ground
        //                   air -> outdoor air (drafts, windows)
        //                   inner -> outdoor air / ground, for surfaces with no outer layer (thin metal)

        public readonly float AirCapacity;                // J/°C to warm the air by 1 °C
        public readonly float InnerCapacity;              // J/°C to warm the inner layer and mass contents by 1 °C
        public readonly float OuterCapacity;              // J/°C to warm the outer layer by 1 °C
        public readonly float ConvectionConductance;      // W/°C between air and inner layers
        public readonly float InnerToOuterConductance;    // W/°C between inner and outer layers
        public readonly float DraftConductance;           // W/°C from air to outdoor air (leakage and holes)
        public readonly float WindowConductance;          // W/°C from air to outdoor air (windows)
        public readonly float InnerToOutdoorConductance;  // W/°C from inner layers to outdoor air (surfaces with no outer layer)
        public readonly float InnerToGroundConductance;   // W/°C from inner layers to the ground (surfaces with no outer layer)
        public readonly float OuterToOutdoorConductance;  // W/°C from outer layers to outdoor air
        public readonly float OuterToGroundConductance;   // W/°C from outer layers to the ground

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
            float innerCapacity = ThermalConstants.CONTENTS_HEAT_CAPACITY * FloorArea;  // contents warm quickly, so they're inner
            float outerCapacity = 0f;
            float innerToOuter = 0f;
            float innerToOutdoor = 0f;
            float innerToGround = 0f;
            float outerToOutdoor = 0f;
            float outerToGround = 0f;
            float structuralSurfaceHeatLoss = 0f;

            foreach (Surface surface in new[] { Walls, Roof, Floor })
            {
                interiorArea += surface.area;
                innerCapacity += surface.GetInnerHeatCapacity();
                outerCapacity += surface.GetOuterHeatCapacity();
                innerToOuter += surface.GetInnerToOuterConductance();

                // Heat leaves from the outer layer, or straight from the inner layer if there's no outer layer.
                float outside = surface.GetOutsideConductance();
                if (surface.HasOuterLayer())
                {
                    if (surface.exposedToAir) outerToOutdoor += outside;
                    else outerToGround += outside;
                }
                else
                {
                    if (surface.exposedToAir) innerToOutdoor += outside;
                    else innerToGround += outside;
                }

                if (surface.exposedToAir) structuralSurfaceHeatLoss += surface.area * surface.material.LeakageRate;
            }

            float structuralIntegrityHeatLoss = profile.AirChangesPerHour * AirVolume;

            AirCapacity = AirVolume * ThermalConstants.AIR_VOLUMETRIC_HEAT_CAPACITY;
            InnerCapacity = innerCapacity;
            OuterCapacity = outerCapacity;
            ConvectionConductance = ThermalConstants.CONVECTION_COEFFICIENT * interiorArea;
            InnerToOuterConductance = innerToOuter;
            DraftConductance = (structuralSurfaceHeatLoss + structuralIntegrityHeatLoss) * ThermalConstants.AIR_VOLUMETRIC_HEAT_CAPACITY / 3600f;
            WindowConductance = ThermalConstants.WINDOW_LOSS * profile.WindowSquare;
            InnerToOutdoorConductance = innerToOutdoor;
            InnerToGroundConductance = innerToGround;
            OuterToOutdoorConductance = outerToOutdoor;
            OuterToGroundConductance = outerToGround;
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
            float totalLoss = DraftConductance + WindowConductance + InnerToOutdoorConductance + InnerToGroundConductance
                + OuterToOutdoorConductance + OuterToGroundConductance;
            float coolHours = totalLoss > 0f ? (InnerCapacity + OuterCapacity) / totalLoss / 3600f : 0f;
            float airMinutes = ConvectionConductance > 0f ? AirCapacity / ConvectionConductance / 60f : 0f;

            return $"[BuildingModel] {name}\n" +
                   $"  geometry: floor {FloorArea:0.#} m², walls {WallArea:0.#} m², roof/ceiling {RoofArea:0.#} m², air {AirVolume:0.#} m³\n" +
                   $"  capacity: air {AirCapacity / 1000f:0.#} kJ/°C, inner {InnerCapacity / 1000000f:0.00} MJ/°C, outer {OuterCapacity / 1000000f:0.00} MJ/°C\n" +
                   $"  W/°C: air<->inner {ConvectionConductance:0}, inner<->outer {InnerToOuterConductance:0}, drafts {DraftConductance:0.#}, windows {WindowConductance:0.#}\n" +
                   $"        inner->outdoor {InnerToOutdoorConductance:0.#}, inner->ground {InnerToGroundConductance:0.#}, " +
                   $"outer->outdoor {OuterToOutdoorConductance:0.#}, outer->ground {OuterToGroundConductance:0.#}\n" +
                   $"  timescales: air follows inner layer in ~{airMinutes:0.#} min, whole building cools in ~{coolHours:0.#} h";
        }
    }
}
