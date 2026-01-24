using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoolHome.Utilities
{
    internal class IndoorSpaces
    {

        public static void LoadIndoorSpaces()
        {

            Dictionary<string, string> dict = CoolHome.indoorSpaces;

            dict.Add("b451484f-4fc5-469f-99e5-fbe4218e68f3", "ForestryLookout");
            dict.Add("17148e0f-a90f-4d23-9c4c-bdeee4a830ab", "AbandonedLookout");
            dict.Add("8b29ee98-3d9f-4ee5-acbb-dded27da5eee", "StoneChurch");
            dict.Add("c4886b0c-e1d7-445c-a871-17b37f57359b", "MountaineersHut");
            dict.Add("b138cff9-dbef-4e37-ae16-ffad66111c8a", "BlackrockWorkshop");
            dict.Add("b0a326f4-b27a-45d0-889e-8ac1ae98136f", "BlackrockBarracks");
            dict.Add("777d66c7-7f9f-4328-b2f6-b53c0caaed01", "BlackrockInfirmiary");
            dict.Add("ab2614de-c778-4cec-aa1f-a3ecf703ca1c", "BlackrockAdmin");
            dict.Add("8e9f6026-82ca-4dc4-94b7-f5a910c284f1", "BlackrockGuardhouse");
            dict.Add("de2aea18-5050-4508-bb25-9e050a60f1ce", "BricklayersRetreat");
            dict.Add("0212c714-bb7f-4056-8d0a-e0b05e9951eb", "MiltonParkOffice");
            dict.Add("a6c46bb6-9df1-49c9-8605-65bdad9190f0", "PensiveLookout");
            dict.Add("9ecbb06b-9bf5-4706-af60-5764b8b342b7", "CanneryWarehouse");
            dict.Add("5fdeee7d-8796-4647-8465-650e19e1af1b", "CanneryWorkshopEntry");
            dict.Add("6a26ef71-113d-47c2-b780-63c72b5b31f3", "CanneryCafeteria");
            dict.Add("d0b7a488-bda8-4dd4-bca1-1d9efffde858", "MaintenanceShedEntry");
          
        }

        public static string FindIndoorSpaceByGUID(string GUID)
        {
            return CoolHome.indoorSpaces.GetValueOrDefault(GUID);
        }
    }
}
