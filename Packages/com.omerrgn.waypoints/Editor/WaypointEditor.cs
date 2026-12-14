using UnityEditor;
using UnityEngine;

//waypoint editörü

[CustomEditor(typeof(Waypoint))]
public class WaypointEditor : Editor
{
    Waypoint Waypoint => target as Waypoint;
    private void OnSceneGUI()
    {
        Handles.color = Color.red;
        for (int i = 0; i < Waypoint.Points.Length; i++)
        {
            EditorGUI.BeginChangeCheck();

            //Handles oluþturma
            Vector3 currentwaypointPoints = Waypoint.CurrentPositions + Waypoint.Points[i];
            var fmh_15_17_638710834749006759 = Quaternion.identity; Vector3 newWaypointPoint = Handles.FreeMoveHandle(currentwaypointPoints, 0.7f,
                new Vector3(0.3f, 0.3f, 0.3f), Handles.SphereHandleCap);

            //yazý oluþturma
            GUIStyle textstyle = new GUIStyle();
            textstyle.fontStyle = FontStyle.Bold;
            textstyle.fontSize = 16;
            textstyle.normal.textColor = Color.yellow;
            Vector3 textAlligment = Vector3.down * 0.35f + Vector3.right * 0.35f;
            Handles.Label(Waypoint.CurrentPositions + Waypoint.Points[i] + textAlligment,
                $"{i + 1}", textstyle);

            EditorGUI.EndChangeCheck();

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(target, "Free move Handle");
                Waypoint.Points[i] = newWaypointPoint - Waypoint.CurrentPositions;
            }

        }
    }
}
