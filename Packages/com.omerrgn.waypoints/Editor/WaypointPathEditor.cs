using UnityEditor;
using UnityEngine;

namespace Omerrgn.Waypoints.Editor
{
    [CustomEditor(typeof(WaypointPath)), CanEditMultipleObjects]
    public class WaypointPathEditor : UnityEditor.Editor
    {
        private void OnSceneGUI()
        {
            var path = (WaypointPath)target;
            Transform pathTransform = path.transform;

            // With CanEditMultipleObjects Unity does not allow serializedObject inside OnSceneGUI,
            // so each selected path is read and written through its own SerializedObject
            using var pathObject = new SerializedObject(path);
            SerializedProperty points = pathObject.FindProperty("points");

            Handles.color = Color.red;
            for (int i = 0; i < points.arraySize; i++)
            {
                SerializedProperty point = points.GetArrayElementAtIndex(i);
                Vector3 position = pathTransform.TransformPoint(point.vector3Value);

                EditorGUI.BeginChangeCheck();
                Vector3 newPosition = Handles.FreeMoveHandle(position, 0.7f,
                    new Vector3(0.3f, 0.3f, 0.3f), Handles.SphereHandleCap);
                if (EditorGUI.EndChangeCheck())
                {
                    point.vector3Value = pathTransform.InverseTransformPoint(newPosition);
                }

                var labelStyle = new GUIStyle();
                labelStyle.fontStyle = FontStyle.Bold;
                labelStyle.fontSize = 16;
                labelStyle.normal.textColor = Color.yellow;
                Vector3 labelOffset = Vector3.down * 0.35f + Vector3.right * 0.35f;
                Handles.Label(newPosition + labelOffset, $"{i + 1}", labelStyle);
            }

            // Records Undo and prefab overrides and marks the scene dirty, only when a point moved
            if (pathObject.ApplyModifiedProperties())
            {
                Undo.SetCurrentGroupName("Move Waypoint");
            }
        }
    }
}
