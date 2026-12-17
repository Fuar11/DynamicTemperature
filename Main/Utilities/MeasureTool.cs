using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace DynamicTemperature.Utilities
{
    // Debug tool for measuring buildings in game.
    // Aim the crosshair at a surface and press MeasureKey to mark point 1, then aim and press again
    // to mark point 2 and show the distance. The next press starts a new measurement.
    // Results go to the HUD and the MelonLoader log. Called every frame from DynamicTemperature.OnUpdate.
    //
    // Tips: for Width/Length use the horizontal distance between the floor at two opposite walls;
    // for WallHeight/RoofHeight use the vertical distance; for a window, mark two opposite corners
    // and read the area.
    internal static class MeasureTool
    {
        public static bool Enabled = true;            // set to false for releases
        public static KeyCode MeasureKey = KeyCode.F7;

        private const float MAX_DISTANCE = 100f;      // m, how far the crosshair ray reaches

        private static Vector3? firstPoint;

        public static void Update()
        {
            if (!Enabled || !Input.GetKeyDown(MeasureKey)) return;

            Camera camera = GameManager.GetMainCamera();
            if (camera == null) return;

            // First solid surface under the crosshair (invisible trigger volumes are ignored).
            if (!Physics.Raycast(camera.transform.position, camera.transform.forward, out RaycastHit hit,
                    MAX_DISTANCE, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                Show("Measure: nothing under the crosshair");
                return;
            }

            if (firstPoint is null)
            {
                firstPoint = hit.point;
                Show("Measure: point 1 set");
                return;
            }

            Vector3 delta = hit.point - firstPoint.Value;
            firstPoint = null;

            float horizontal = new Vector2(delta.x, delta.z).magnitude;
            float vertical = Mathf.Abs(delta.y);

            Show($"Distance {delta.magnitude:0.00} m | horizontal {horizontal:0.00} m | vertical {vertical:0.00} m | area {horizontal * vertical:0.00} m²");
            MelonLogger.Msg($"[Measure] dx {delta.x:0.00}, dy {delta.y:0.00}, dz {delta.z:0.00}");
        }

        private static void Show(string message)
        {
            HUDMessage.AddMessage(message, false, true);
            MelonLogger.Msg(message);
        }
    }
}
