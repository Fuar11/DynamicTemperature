using ModData;
using MelonLoader;
using TLD.TinyJSON;

namespace DynamicTemperature
{
    internal class SaveManager
    {
        ModDataManager dm = new ModDataManager("DynamicTemperature", true);

        public void SaveSpaceManager(DynamicTempManagerProxy sm)
        {
            string dataString = JSON.Dump(sm);
            dm.Save(dataString);
        }

        public DynamicTempManagerProxy LoadSpaceManager()
        {
            string? dataString = dm.Load();
            if (dataString is null) {
                return new DynamicTempManagerProxy();
            }

            DynamicTempManagerProxy? data = JSON.Load(dataString).Make<DynamicTempManagerProxy>();
            return data is not null ? data : new DynamicTempManagerProxy();
        }
    }
}
