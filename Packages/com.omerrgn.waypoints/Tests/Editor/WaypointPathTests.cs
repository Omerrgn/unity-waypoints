using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Omerrgn.Waypoints.Editor.Tests
{
    // In Edit mode Start never runs, so these also check that nothing waits for it
    public class WaypointPathTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        private WaypointPath CreatePath(params Vector3[] points)
        {
            WaypointPath path = CreateObject("Path").AddComponent<WaypointPath>();
            if (points.Length > 0)
            {
                // The points have no public setter; the editor writes them through SerializedProperty
                typeof(WaypointPath).GetField("points", BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(path, points);
            }

            return path;
        }

        private GameObject CreateObject(string name)
        {
            var gameObject = new GameObject(name);
            _created.Add(gameObject);
            return gameObject;
        }

        private static void AssertClose(Vector3 expected, Vector3 actual)
        {
            Assert.That(Vector3.Distance(expected, actual), Is.LessThan(1e-4f), $"expected {expected}, got {actual}");
        }

        [Test]
        public void HasNoPointsAfterAddComponent()
        {
            WaypointPath path = CreatePath();
            Assert.That(path.Count, Is.Zero);
            Assert.That(path.IsClosed, Is.False);
        }

        [Test]
        public void LocalPositionIsThePointAsEntered()
        {
            WaypointPath path = CreatePath(new Vector3(1, 2, 3), new Vector3(4, 5, 6));
            path.transform.SetPositionAndRotation(new Vector3(5, 0, 0), Quaternion.Euler(0, 90, 0));

            Assert.That(path.Count, Is.EqualTo(2));
            AssertClose(new Vector3(4, 5, 6), path.GetLocalPosition(1));
        }

        [Test]
        public void PositionFollowsTheObject()
        {
            WaypointPath path = CreatePath(new Vector3(1, 0, 0));
            path.transform.position = new Vector3(5, 0, 0);
            AssertClose(new Vector3(6, 0, 0), path.GetPosition(0));

            path.transform.position = new Vector3(0, 2, 0);
            AssertClose(new Vector3(1, 2, 0), path.GetPosition(0));
        }

        [Test]
        public void PositionUsesRotationAndScale()
        {
            WaypointPath path = CreatePath(new Vector3(1, 0, 0));
            path.transform.SetPositionAndRotation(new Vector3(5, 0, 0), Quaternion.Euler(0, 90, 0));
            path.transform.localScale = new Vector3(2, 2, 2);

            AssertClose(new Vector3(5, 0, -2), path.GetPosition(0));
        }

        [Test]
        public void PositionUsesTheParent()
        {
            WaypointPath path = CreatePath(new Vector3(0, 0, 1));
            Transform parent = CreateObject("Parent").transform;
            parent.SetPositionAndRotation(new Vector3(0, 0, 10), Quaternion.Euler(0, 180, 0));
            path.transform.SetParent(parent, false);

            AssertClose(new Vector3(0, 0, 9), path.GetPosition(0));
        }

        [Test]
        public void PositionIsRightWhenTheComponentIsDisabled()
        {
            WaypointPath path = CreatePath(new Vector3(1, 0, 0));
            path.enabled = false;
            path.transform.position = new Vector3(5, 0, 0);

            AssertClose(new Vector3(6, 0, 0), path.GetPosition(0));
        }

        [Test]
        public void PositionIsRightWhenTheObjectIsInactive()
        {
            WaypointPath path = CreatePath(new Vector3(1, 0, 0));
            path.gameObject.SetActive(false);
            path.transform.position = new Vector3(5, 0, 0);

            AssertClose(new Vector3(6, 0, 0), path.GetPosition(0));
        }

        [Test]
        public void IndexOutOfRangeThrows()
        {
            WaypointPath path = CreatePath(Vector3.zero);

            Assert.Throws<ArgumentOutOfRangeException>(() => path.GetPosition(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => path.GetPosition(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => path.GetLocalPosition(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => CreatePath().GetPosition(0));
        }

        [Test]
        public void CanBeClosedFromCode()
        {
            WaypointPath path = CreatePath();
            path.IsClosed = true;
            Assert.That(path.IsClosed, Is.True);
        }
    }
}
