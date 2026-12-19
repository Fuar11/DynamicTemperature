namespace DynamicTemperature
{
    // How the floor meets the ground, picked by SceneProfile.FloorTag.
    public enum FloorType
    {
        Slab,        // floor sits directly on the ground (loses heat to the ground at 0 °C)
        Raised,      // floor raised over a crawlspace or posts (loses heat to outdoor air through a gap)
        Underground  // earth-sheltered or below ground (mostly in contact with the ground)
    }
}
