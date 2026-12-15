namespace DynamicTemperature
{
    // How the floor meets the ground, picked by SceneProfile.FloorTag.
    public enum FloorType
    {
        Slab,        // "SLAB": floor sits directly on the ground (loses heat to the ground at 0 °C)
        Raised,      // "RAISED": floor raised over a crawlspace or posts (loses heat to outdoor air through a gap)
        Underground  // "UNDERGROUND": earth-sheltered or below ground (mostly in contact with the ground)
    }
}
