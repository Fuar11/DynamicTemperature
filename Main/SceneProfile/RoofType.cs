namespace DynamicTemperature
{
    // Roof shape, picked by SceneProfile.RoofTag. Slopes run across Width; the ridge runs along Length.
    // RoofHeight is the rise from the top of the walls to the ridge.
    public enum RoofType
    {
        Flat,
        Gable,    // two slopes, triangular end walls
        Hip,      // slopes on all four sides, no end walls
        Shed,     // single slope. one tall side wall and two triangular ends
        AFrame, // duh
        Quonset,   // half-cylinder, Width is the diameter (RoofHeight ignored)
        Bunker // flat roof, underground (RoofHeight ignored)
    }
}
