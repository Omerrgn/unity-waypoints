using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Omerrgn.Waypoints.Editor.Tests
{
    // The handles themselves need a Scene view and a mouse, so they are checked by hand
    public class WaypointPathEditorTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
            Tools.hidden = false;
        }

        private WaypointPath CreatePath()
        {
            var gameObject = new GameObject("Path");
            _created.Add(gameObject);
            return gameObject.AddComponent<WaypointPath>();
        }

        private UnityEditor.Editor CreateEditor(params Object[] targets)
        {
            UnityEditor.Editor editor = UnityEditor.Editor.CreateEditor(targets);
            _created.Add(editor);
            return editor;
        }

        [Test]
        public void EditsSeveralPathsAtOnce()
        {
            UnityEditor.Editor editor = CreateEditor(CreatePath(), CreatePath());
            Assert.That(editor, Is.InstanceOf<WaypointPathEditor>());
        }

        [Test]
        public void ShowsTheToolsAgainWhenItCloses()
        {
            UnityEditor.Editor editor = CreateEditor(CreatePath());

            // What selecting a point with the Move tool does
            typeof(WaypointPathEditor).GetMethod("SetToolsHidden", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(editor, new object[] { true });
            Assert.That(Tools.hidden, Is.True);

            Object.DestroyImmediate(editor);
            Assert.That(Tools.hidden, Is.False);
        }

        [Test]
        public void LeavesToolsHiddenBySomeoneElse()
        {
            Tools.hidden = true;
            UnityEditor.Editor editor = CreateEditor(CreatePath());

            Object.DestroyImmediate(editor);
            Assert.That(Tools.hidden, Is.True);
        }
    }
}
