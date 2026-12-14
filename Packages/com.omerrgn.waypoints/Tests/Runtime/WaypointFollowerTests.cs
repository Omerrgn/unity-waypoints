using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Mode = Omerrgn.Waypoints.WaypointFollower.FollowMode;

namespace Omerrgn.Waypoints.Tests
{
    public class WaypointFollowerTests
    {
        // Every frame lasts exactly this long, so distances can be checked frame by frame
        private const float FrameTime = 0.02f;

        private readonly List<GameObject> _created = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            Time.captureDeltaTime = FrameTime;
        }

        // Runs even when an assertion fails, so nothing a test created can disturb the next one
        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            foreach (GameObject created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        private WaypointPath CreatePath(bool closed, params Vector3[] points)
        {
            var gameObject = new GameObject("Path");
            _created.Add(gameObject);
            var path = gameObject.AddComponent<WaypointPath>();
            SetField(path, "points", points);
            path.IsClosed = closed;
            return path;
        }

        private WaypointFollower CreateFollower(WaypointPath path, Mode mode, float speed,
            bool startAtFirstPoint = true, bool faceMovement = false, Vector3 position = default)
        {
            var gameObject = new GameObject("Follower");
            _created.Add(gameObject);
            gameObject.transform.position = position;
            var follower = gameObject.AddComponent<WaypointFollower>();
            SetField(follower, "startAtFirstPoint", startAtFirstPoint);
            SetField(follower, "faceMovement", faceMovement);
            follower.Mode = mode;
            follower.Speed = speed;
            follower.Path = path;
            return follower;
        }

        // These fields are set in the Inspector and have no public setter
        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        }

        private static List<int> RecordPoints(WaypointFollower follower)
        {
            var reached = new List<int>();
            follower.PointReached.AddListener(reached.Add);
            return reached;
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private static void AssertClose(Vector3 expected, Vector3 actual, float tolerance = 1e-3f)
        {
            Assert.That(Vector3.Distance(expected, actual), Is.LessThan(tolerance), $"expected {expected}, got {actual}");
        }

        private static void AssertStartsWith(int[] expected, List<int> actual)
        {
            Assert.That(actual.GetRange(0, Mathf.Min(expected.Length, actual.Count)), Is.EqualTo(expected),
                "got " + string.Join(",", actual));
        }

        [Test]
        public void SpeedCannotBeNegative()
        {
            WaypointFollower follower = CreateFollower(null, Mode.Once, 10f);
            follower.Speed = -5f;
            Assert.That(follower.Speed, Is.Zero);
        }

        [UnityTest]
        public IEnumerator OnceVisitsEveryPointInOrderAndStops()
        {
            WaypointPath path = CreatePath(false, Vector3.zero, new Vector3(2, 0, 0), new Vector3(2, 0, 2));
            WaypointFollower follower = CreateFollower(path, Mode.Once, 10f, position: new Vector3(10, 0, 10));
            List<int> reached = RecordPoints(follower);
            int ends = 0;
            follower.EndReached.AddListener(() => ends++);

            for (int i = 0; i < 100 && !follower.IsFinished; i++)
            {
                yield return null;
            }

            yield return Frames(5);

            Assert.That(follower.IsFinished, Is.True);
            Assert.That(reached, Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(ends, Is.EqualTo(1));
            AssertClose(new Vector3(2, 0, 2), follower.transform.position);
        }

        [UnityTest]
        public IEnumerator LeftoverDistanceCarriesPastACorner()
        {
            WaypointPath path = CreatePath(false, Vector3.zero, new Vector3(1, 0, 0), new Vector3(1, 0, 1));
            WaypointFollower follower = CreateFollower(path, Mode.Once, 15f); // 0.3 per frame

            yield return Frames(4);

            AssertClose(new Vector3(1, 0, 0.2f), follower.transform.position, 1e-4f);
        }

        [UnityTest]
        public IEnumerator FastFollowerPassesSeveralPointsInOneFrame()
        {
            WaypointPath path = CreatePath(false, Vector3.zero, new Vector3(2, 0, 0), new Vector3(2, 0, 2));
            WaypointFollower follower = CreateFollower(path, Mode.Once, 1000f); // 20 per frame
            List<int> reached = RecordPoints(follower);

            yield return null;

            Assert.That(follower.IsFinished, Is.True);
            Assert.That(reached, Is.EqualTo(new[] { 0, 1, 2 }));
            AssertClose(new Vector3(2, 0, 2), follower.transform.position);
        }

        [UnityTest]
        public IEnumerator LoopJumpsBackToTheStartOfAnOpenPath()
        {
            WaypointPath path = CreatePath(false, Vector3.zero, new Vector3(1, 0, 0), new Vector3(2, 0, 0));
            WaypointFollower follower = CreateFollower(path, Mode.Loop, 10f);
            List<int> reached = RecordPoints(follower);

            float previousX = 0f;
            for (int i = 0; i < 40; i++)
            {
                yield return null;
                float x = follower.transform.position.x;

                // Going back means it jumped to the first point; it never walks back along the path
                if (x < previousX)
                {
                    Assert.That(x, Is.LessThan(0.25f), $"frame {i}");
                }

                previousX = x;
            }

            AssertStartsWith(new[] { 0, 1, 2, 0, 1, 2 }, reached);
        }

        [UnityTest]
        public IEnumerator LoopGoesOnAroundAClosedPath()
        {
            WaypointPath path = CreatePath(true, Vector3.zero, new Vector3(1, 0, 0), new Vector3(1, 0, 1));
            WaypointFollower follower = CreateFollower(path, Mode.Loop, 10f);
            List<int> reached = RecordPoints(follower);
            int ends = 0;
            follower.EndReached.AddListener(() => ends++);

            yield return Frames(60);

            AssertStartsWith(new[] { 0, 1, 2, 0, 1, 2, 0 }, reached);
            Assert.That(ends, Is.Zero);
            Assert.That(follower.IsFinished, Is.False);
        }

        [UnityTest]
        public IEnumerator PingPongTurnsBackAtTheEnds()
        {
            WaypointPath path = CreatePath(false, Vector3.zero, new Vector3(1, 0, 0), new Vector3(2, 0, 0));
            WaypointFollower follower = CreateFollower(path, Mode.PingPong, 10f);
            List<int> reached = RecordPoints(follower);

            yield return Frames(50);

            AssertStartsWith(new[] { 0, 1, 2, 1, 0, 1, 2 }, reached);
            Assert.That(follower.IsFinished, Is.False);
        }

        [UnityTest]
        public IEnumerator PingPongGoesAroundAClosedPathAndBack()
        {
            WaypointPath path = CreatePath(true, Vector3.zero, new Vector3(1, 0, 0), new Vector3(1, 0, 1));
            WaypointFollower follower = CreateFollower(path, Mode.PingPong, 10f);
            List<int> reached = RecordPoints(follower);

            yield return Frames(60);

            AssertStartsWith(new[] { 0, 1, 2, 0, 2, 1, 0, 1 }, reached);
        }

        [UnityTest]
        public IEnumerator OpeningAClosedPathMidLapHeadsForTheLastPoint()
        {
            WaypointPath path = CreatePath(true, Vector3.zero, new Vector3(1, 0, 0), new Vector3(1, 0, 1));
            WaypointFollower follower = CreateFollower(path, Mode.Once, 10f);
            List<int> reached = RecordPoints(follower);
            for (int i = 0; i < 100 && !reached.Contains(2); i++)
            {
                yield return null;
            }

            // On the closing line, heading back to the first point
            Assert.That(follower.TargetIndex, Is.EqualTo(0));
            path.IsClosed = false;
            Assert.That(follower.TargetIndex, Is.EqualTo(2));

            yield return Frames(10);
            Assert.That(follower.IsFinished, Is.True);
            AssertClose(new Vector3(1, 0, 1), follower.transform.position);
        }

        [UnityTest]
        public IEnumerator OpenPathWithOnePointStopsThereInEveryMode()
        {
            return OnePointPathStopsThere(false);
        }

        [UnityTest]
        public IEnumerator ClosedPathWithOnePointStopsThereInEveryMode()
        {
            return OnePointPathStopsThere(true);
        }

        private IEnumerator OnePointPathStopsThere(bool closed)
        {
            WaypointPath path = CreatePath(closed, new Vector3(3, 0, 0));
            WaypointFollower[] followers =
            {
                CreateFollower(path, Mode.Loop, 10f, startAtFirstPoint: false),
                CreateFollower(path, Mode.PingPong, 10f, startAtFirstPoint: false)
            };
            List<int>[] reached = { RecordPoints(followers[0]), RecordPoints(followers[1]) };
            int ends = 0;
            foreach (WaypointFollower follower in followers)
            {
                follower.EndReached.AddListener(() => ends++);
            }

            yield return Frames(30);

            for (int i = 0; i < followers.Length; i++)
            {
                Assert.That(followers[i].IsFinished, Is.True);
                Assert.That(reached[i], Is.EqualTo(new[] { 0 }));
                AssertClose(new Vector3(3, 0, 0), followers[i].transform.position);
            }

            Assert.That(ends, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator OpenPathWhosePointsAllMeetDoesNotHang()
        {
            return PointsThatAllMeetDoNotHang(false);
        }

        [UnityTest]
        public IEnumerator ClosedPathWhosePointsAllMeetDoesNotHang()
        {
            return PointsThatAllMeetDoNotHang(true);
        }

        private IEnumerator PointsThatAllMeetDoNotHang(bool closed)
        {
            WaypointPath path = CreatePath(closed, Vector3.one, Vector3.one, Vector3.one);
            WaypointFollower follower = CreateFollower(path, Mode.Loop, 10f);
            List<int> reached = RecordPoints(follower);

            yield return Frames(3);

            Assert.That(reached.Count, Is.InRange(1, 3 * 4));
            AssertClose(Vector3.one, follower.transform.position);
        }

        [UnityTest]
        public IEnumerator DeactivatingTheObjectStartsThePathOver()
        {
            WaypointPath path = CreatePath(false, Vector3.zero, new Vector3(1, 0, 0));
            WaypointFollower follower = CreateFollower(path, Mode.Once, 10f);
            for (int i = 0; i < 20 && !follower.IsFinished; i++)
            {
                yield return null;
            }

            Assert.That(follower.IsFinished, Is.True);

            // What a pool does on release and get
            follower.gameObject.SetActive(false);
            follower.transform.position = new Vector3(5, 5, 5);
            follower.gameObject.SetActive(true);
            List<int> reached = RecordPoints(follower);
            Assert.That(follower.IsFinished, Is.False);

            yield return null;

            Assert.That(reached, Is.EqualTo(new[] { 0 }));
            AssertClose(new Vector3(0.2f, 0, 0), follower.transform.position);
        }

        [UnityTest]
        public IEnumerator DisablingTheComponentPausesIt()
        {
            WaypointPath path = CreatePath(false, Vector3.zero, new Vector3(4, 0, 0));
            WaypointFollower follower = CreateFollower(path, Mode.Once, 10f);
            yield return Frames(5);
            AssertClose(new Vector3(1, 0, 0), follower.transform.position);

            follower.enabled = false;
            yield return Frames(5);
            AssertClose(new Vector3(1, 0, 0), follower.transform.position);

            follower.enabled = true;
            yield return null;
            AssertClose(new Vector3(1.2f, 0, 0), follower.transform.position);
            Assert.That(follower.TargetIndex, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TurnsTowardTheNextPoint()
        {
            WaypointPath path = CreatePath(false, Vector3.zero, new Vector3(1, 0, 0), new Vector3(1, 0, 5));
            WaypointFollower follower = CreateFollower(path, Mode.Once, 10f, faceMovement: true);
            Transform transform = follower.transform;

            yield return null;

            // Jumping to the first point turns it at once, so it does not spin in place
            Assert.That(Vector3.Angle(transform.forward, Vector3.right), Is.LessThan(0.5f));

            yield return Frames(5);

            // At 720 degrees per second it is only part of the way round the corner
            Assert.That(Vector3.Angle(transform.forward, Vector3.forward), Is.InRange(10f, 80f));

            yield return Frames(15);
            Assert.That(Vector3.Angle(transform.forward, Vector3.forward), Is.LessThan(0.5f));
        }

        [UnityTest]
        public IEnumerator FollowsAPathThatMoves()
        {
            WaypointPath path = CreatePath(false, Vector3.zero, new Vector3(4, 0, 0));
            WaypointFollower follower = CreateFollower(path, Mode.Once, 10f);
            yield return Frames(5);

            path.transform.position = new Vector3(0, 0, 10);
            for (int i = 0; i < 200 && !follower.IsFinished; i++)
            {
                yield return null;
            }

            Assert.That(follower.IsFinished, Is.True);
            AssertClose(new Vector3(4, 0, 10), follower.transform.position);
        }

        [UnityTest]
        public IEnumerator WalksToTheFirstPointWhenNotStartingThere()
        {
            WaypointPath path = CreatePath(false, Vector3.zero, new Vector3(1, 0, 0));
            WaypointFollower follower = CreateFollower(path, Mode.Once, 10f, startAtFirstPoint: false,
                position: new Vector3(-2, 0, 0));
            List<int> reached = RecordPoints(follower);

            yield return Frames(5);
            AssertClose(new Vector3(-1, 0, 0), follower.transform.position);
            Assert.That(reached, Is.Empty);

            yield return Frames(6);
            AssertStartsWith(new[] { 0 }, reached);
        }

        [UnityTest]
        public IEnumerator WarnsOnceWhenThereIsNoPath()
        {
            int warnings = 0;

            void CountWarnings(string message, string stackTrace, LogType type)
            {
                if (type == LogType.Warning && message.Contains("has no path to follow"))
                {
                    warnings++;
                }
            }

            Application.logMessageReceived += CountWarnings;
            try
            {
                WaypointFollower follower = CreateFollower(null, Mode.Once, 10f, position: new Vector3(1, 2, 3));
                yield return Frames(5);

                Assert.That(warnings, Is.EqualTo(1));
                AssertClose(new Vector3(1, 2, 3), follower.transform.position);
                Assert.That(follower.TargetIndex, Is.EqualTo(-1));
            }
            finally
            {
                Application.logMessageReceived -= CountWarnings;
            }
        }

        [UnityTest]
        public IEnumerator HandlerThatRemovesThePathStopsTheFollower()
        {
            WaypointPath path = CreatePath(false, Vector3.zero, new Vector3(1, 0, 0), new Vector3(2, 0, 0));
            WaypointFollower follower = CreateFollower(path, Mode.Once, 1000f);
            follower.PointReached.AddListener(index =>
            {
                if (index == 1)
                {
                    follower.Path = null;
                }
            });

            yield return Frames(3);

            AssertClose(new Vector3(1, 0, 0), follower.transform.position);
            Assert.That(follower.TargetIndex, Is.EqualTo(-1));
        }

        [UnityTest]
        public IEnumerator EndHandlerCanReleaseItToAPool()
        {
            WaypointPath path = CreatePath(false, Vector3.zero, new Vector3(1, 0, 0));
            WaypointFollower follower = CreateFollower(path, Mode.Once, 1000f);
            List<int> reached = RecordPoints(follower);
            int ends = 0;
            follower.EndReached.AddListener(() =>
            {
                ends++;
                follower.gameObject.SetActive(false);
            });

            yield return null;
            Assert.That(follower.gameObject.activeSelf, Is.False);
            Assert.That(follower.IsFinished, Is.False, "deactivating should have restarted it");

            follower.gameObject.SetActive(true);
            yield return null;

            Assert.That(reached, Is.EqualTo(new[] { 0, 1, 0, 1 }));
            Assert.That(ends, Is.EqualTo(2));
        }
    }
}
