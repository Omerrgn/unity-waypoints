using UnityEditor;
using UnityEngine;

namespace Omerrgn.Waypoints.Editor
{
    // Editor for the waypoints
    [CustomEditor(typeof(WaypointPath))]
    public class WaypointPathEditor : UnityEditor.Editor
    {
        private WaypointPath Path => target as WaypointPath;

        private void OnSceneGUI()
        {
            Handles.color = Color.red;
            for (int i = 0; i < Path.Points.Length; i++)
            {
                EditorGUI.BeginChangeCheck();

                // Create the handle
                Vector3 currentPoint = Path.CurrentPosition + Path.Points[i];
                Vector3 newPoint = Handles.FreeMoveHandle(currentPoint, 0.7f,
                    new Vector3(0.3f, 0.3f, 0.3f), Handles.SphereHandleCap);

                // Create the label
                var labelStyle = new GUIStyle();
                labelStyle.fontStyle = FontStyle.Bold;
                labelStyle.fontSize = 16;
                labelStyle.normal.textColor = Color.yellow;
                Vector3 labelOffset = Vector3.down * 0.35f + Vector3.right * 0.35f;
                Handles.Label(Path.CurrentPosition + Path.Points[i] + labelOffset,
                    $"{i + 1}", labelStyle);

                EditorGUI.EndChangeCheck();

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(target, "Move Waypoint");
                    Path.Points[i] = newPoint - Path.CurrentPosition;
                }
            }
        }
    }
}
