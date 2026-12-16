namespace DynamicTemperature
{
    // Roof shape, picked by SceneProfile.RoofTag. Slopes run across Width; the ridge runs along Length.
    // RoofHeight is the rise from the top of the walls to the ridge.
    public enum RoofType
    {
        Flat,
        Gable,    // "GABLE": two slopes, triangular end walls
        Hip,      // "HIP": slopes on all four sides, no end walls
        Shed,     // "SHED": single slope (lean-to); one tall side wall and two triangular ends
        AFrame,
        Quonset,   // "QUONSET": half-cylinder, Width is the diameter (RoofHeight ignored)
        Bunker // "BUNKER": flat roof, underground (RoofHeight ignored)
    }
}
