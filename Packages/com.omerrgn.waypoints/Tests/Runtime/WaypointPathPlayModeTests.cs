using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Omerrgn.Waypoints.Tests
{
    public class WaypointPathPlayModeTests
    {
        private GameObject _pathObject;

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_pathObject);
        }

        // The original code kept the position it had when the game started
        [UnityTest]
        public IEnumerator PathMovesWithTheObjectDuringPlay()
        {
            _pathObject = new GameObject("Path");
            var path = _pathObject.AddComponent<WaypointPath>();
            typeof(WaypointPath).GetField("points", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(path, new[] { new Vector3(1, 0, 0) });

            yield return null;
            path.transform.position = new Vector3(5, 0, 0);

            Assert.That(Vector3.Distance(new Vector3(6, 0, 0), path.GetPosition(0)), Is.LessThan(1e-4f));
        }
    }
}
