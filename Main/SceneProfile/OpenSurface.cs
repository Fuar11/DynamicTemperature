namespace DynamicTemperature
{
    // An opening in a space that can be opened and closed, like a window or door, in Seamless Interiors
    public class OpenSurface
    {
        public string id = "";
        public bool open;
        public float area;  // m²

        public OpenSurface() { }

        public OpenSurface(string id, bool open, float area)
        {
            this.id = id;
            this.open = open;
            this.area = area;
        }
    }
}
