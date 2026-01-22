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
          
        }

        public static string FindIndoorSpaceByGUID(string GUID)
        {
            return CoolHome.indoorSpaces.GetValueOrDefault(GUID);
        }
    }
}
