using UnityEditor;
using UnityEngine;

namespace Omerrgn.Waypoints.Editor
{
    [CustomEditor(typeof(WaypointPath)), CanEditMultipleObjects]
    public class WaypointPathEditor : UnityEditor.Editor
    {
        // Fraction of HandleUtility.GetHandleSize, so the handles keep the same size on screen when zooming
        private const float HandleScale = 0.2f;

        private static readonly int PointHandleHint = "WaypointPathEditor.Point".GetHashCode();
        private static GUIStyle _labelStyle;

        // The point that gets axis handles with the Move tool. Its path is kept too, because one editor
        // serves every selected path.
        private WaypointPath _selectedPath;
        private int _selectedIndex;
        private bool _toolsHidden;

        private void OnDisable()
        {
            Deselect();
        }

        private void OnSceneGUI()
        {
            var path = (WaypointPath)target;
            Transform pathTransform = path.transform;

            // With CanEditMultipleObjects Unity does not allow serializedObject inside OnSceneGUI,
            // so each selected path is read and written through its own SerializedObject
            using var pathObject = new SerializedObject(path);
            SerializedProperty points = pathObject.FindProperty("points");

            Event current = Event.current;
            if (_selectedPath != null && current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
            {
                Deselect();
                current.Use();
            }
            else if (_selectedPath == path && _selectedIndex >= points.arraySize)
            {
                Deselect();
            }

            // They replace the object's own Move handle, which may sit on the same spot as the point
            bool axisHandles = _selectedPath != null && Tools.current == Tool.Move;
            SetToolsHidden(axisHandles);

            _labelStyle ??= CreateLabelStyle();
            Quaternion axisRotation = Tools.pivotRotation == PivotRotation.Local
                ? pathTransform.rotation
                : Quaternion.identity;
            Vector3 labelDirection = GetLabelDirection();

            for (int i = 0; i < points.arraySize; i++)
            {
                SerializedProperty point = points.GetArrayElementAtIndex(i);
                Vector3 position = pathTransform.TransformPoint(point.vector3Value);
                float size = HandleUtility.GetHandleSize(position) * HandleScale;
                bool selected = _selectedPath == path && _selectedIndex == i;
                int controlId = GUIUtility.GetControlID(PointHandleHint, FocusType.Passive);

                EditorGUI.BeginChangeCheck();
                Handles.color = selected ? Handles.selectedColor : Color.red;
                Vector3 newPosition = Handles.FreeMoveHandle(controlId, position, size, EditorSnapSettings.move,
                    Handles.SphereHandleCap);
                if (selected && axisHandles)
                {
                    // Moves along one axis, so the point's height does not drift in an angled view
                    newPosition = Handles.PositionHandle(newPosition, axisRotation);
                }

                if (EditorGUI.EndChangeCheck())
                {
                    point.vector3Value = pathTransform.InverseTransformPoint(newPosition);
                }

                // Pressing a point selects it
                if (GUIUtility.hotControl == controlId)
                {
                    _selectedPath = path;
                    _selectedIndex = i;
                }

                Handles.Label(newPosition + labelDirection * (size * 0.5f), (i + 1).ToString(), _labelStyle);
            }

            // Records Undo and prefab overrides and marks the scene dirty, only when a point moved
            if (pathObject.ApplyModifiedProperties())
            {
                Undo.SetCurrentGroupName("Move Waypoint");
            }
        }

        private void Deselect()
        {
            _selectedPath = null;
            SetToolsHidden(false);
        }

        // Tools.hidden is shared by the whole editor, so only a change this editor made is undone
        private void SetToolsHidden(bool hidden)
        {
            if (hidden != _toolsHidden)
            {
                Tools.hidden = hidden;
                _toolsHidden = hidden;
            }
        }

        // Below and to the right of the point on screen, from any view angle
        private static Vector3 GetLabelDirection()
        {
            Camera camera = Camera.current;
            return camera != null
                ? camera.transform.right - camera.transform.up
                : Vector3.right + Vector3.down;
        }

        private static GUIStyle CreateLabelStyle()
        {
            var style = new GUIStyle { fontStyle = FontStyle.Bold, fontSize = 16 };
            style.normal.textColor = Color.yellow;
            return style;
        }
    }
}
