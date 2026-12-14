using System;
using UnityEngine;

namespace Omerrgn.Waypoints
{
    // A path for objects to follow. The points are in the object's local space, so the path moves,
    // rotates and scales with the object, in Edit mode and during play.
    public class WaypointPath : MonoBehaviour
    {
        [SerializeField] private Vector3[] points = new Vector3[0];

        public int Count => points.Length;

        // World position of a point
        public Vector3 GetPosition(int index)
        {
            return transform.TransformPoint(GetLocalPosition(index));
        }

        // Position of a point relative to the object, as entered in the Inspector
        public Vector3 GetLocalPosition(int index)
        {
            if (index < 0 || index >= points.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index,
                    $"'{name}' has {points.Length} points.");
            }

            return points[index];
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < points.Length; i++)
            {
                Gizmos.DrawWireSphere(GetPosition(i), 0.5f);
            }

            Gizmos.color = Color.gray;
            for (int i = 0; i < points.Length - 1; i++)
            {
                Gizmos.DrawLine(GetPosition(i), GetPosition(i + 1));
            }
        }
    }
}
