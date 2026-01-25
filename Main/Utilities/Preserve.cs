using UnityEngine;
using MelonLoader;

namespace DynamicTemperature.Utilities
{
    [RegisterTypeInIl2Cpp]
    internal class Preserve : MonoBehaviour
    {
        void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        public void Destroy()
        {
            Destroy(gameObject);
        }
    }
}
