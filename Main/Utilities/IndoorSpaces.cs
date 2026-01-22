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
          
        }

        public static string FindIndoorSpaceByGUID(string GUID)
        {
            return CoolHome.indoorSpaces.GetValueOrDefault(GUID);
        }
    }
}
