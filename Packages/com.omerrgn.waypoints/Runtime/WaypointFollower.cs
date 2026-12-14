using UnityEngine;
using UnityEngine.Events;

namespace Omerrgn.Waypoints
{
    // Moves the object along a WaypointPath at a constant speed. The transform is moved directly;
    // physics is not involved.
    [DisallowMultipleComponent]
    public class WaypointFollower : MonoBehaviour
    {
        public enum FollowMode
        {
            Once,
            Loop,
            PingPong
        }

        // Closer than this the direction to the target is too short to turn toward
        private const float MinTurnDistance = 0.001f;

        [SerializeField] private WaypointPath path;

        [Tooltip("Units per second")]
        [SerializeField, Min(0f)] private float speed = 5f;

        [Tooltip("Once stops at the end. Loop starts over: it goes on around a closed path and jumps " +
                 "back to the first point of an open one. PingPong turns back at each end.")]
        [SerializeField] private FollowMode mode = FollowMode.Once;

        [Tooltip("Jump to the first point when starting. Off: walk there from where the object is.")]
        [SerializeField] private bool startAtFirstPoint = true;

        [Tooltip("Turn the object's forward (blue) axis toward the point it is moving to")]
        [SerializeField] private bool faceMovement = true;

        [Tooltip("Degrees per second")]
        [SerializeField, Min(0f)] private float turnSpeed = 720f;

        [Tooltip("Called with the index of each point the follower reaches")]
        [SerializeField] private UnityEvent<int> onPointReached = new UnityEvent<int>();

        [Tooltip("Called when the follower stops at the end of the path")]
        [SerializeField] private UnityEvent onEndReached = new UnityEvent();

        // Stops are the points in the order they are visited. A closed path ends back at its first
        // point, so it has one more stop than it has points.
        private int _targetStop;
        private int _direction = 1;
        private bool _finished;
        private bool _jumpToStart;
        private bool _snapTurn;
        private bool _warned;

        // Setting a path starts it from the beginning
        public WaypointPath Path
        {
            get => path;
            set
            {
                path = value;
                Restart();
            }
        }

        public float Speed
        {
            get => speed;
            set => speed = Mathf.Max(0f, value);
        }

        public FollowMode Mode
        {
            get => mode;
            set => mode = value;
        }

        // The point the follower is moving to, or -1 without a path
        public int TargetIndex => HasPoints ? Mathf.Min(_targetStop, LastStop) % path.Count : -1;

        public bool IsFinished => _finished;

        public UnityEvent<int> PointReached => onPointReached;

        public UnityEvent EndReached => onEndReached;

        private bool HasPoints => path != null && path.Count > 0;

        private int LastStop => path.IsClosed && path.Count > 1 ? path.Count : path.Count - 1;

        private void Awake()
        {
            Restart();
        }

        // Disabling only this component pauses the follower. Deactivating the object, as a pool does
        // on release, makes it start over when it is active again.
        private void OnDisable()
        {
            if (!gameObject.activeInHierarchy)
            {
                Restart();
            }
        }

        public void Restart()
        {
            _targetStop = 0;
            _direction = 1;
            _finished = false;
            _jumpToStart = startAtFirstPoint;
            _snapTurn = false;
            _warned = false;
        }

        private void Update()
        {
            if (_finished)
            {
                return;
            }

            if (!HasPoints)
            {
                if (!_warned)
                {
                    _warned = true;
                    Debug.LogWarning($"'{name}' has no path to follow, or its path has no points.", this);
                }

                return;
            }

            Move(speed * Time.deltaTime);

            if (faceMovement)
            {
                TurnTowardTarget();
            }
        }

        private void Move(float distance)
        {
            // Each pass reaches a stop or uses up the distance. Limiting the passes keeps a path whose
            // points all lie in one place from looping forever.
            int passes = path.Count + 1;
            for (int pass = 0; pass < passes; pass++)
            {
                // An event handler may have stopped the follower, released it to a pool or changed its path
                if (_finished || !isActiveAndEnabled || !HasPoints)
                {
                    return;
                }

                // The path may have lost points since the last pass
                _targetStop = Mathf.Min(_targetStop, LastStop);

                if (_jumpToStart)
                {
                    _jumpToStart = false;
                    _snapTurn = true;
                    transform.position = path.GetPosition(0);
                }

                Vector3 position = transform.position;
                Vector3 target = path.GetPosition(TargetIndex);
                float toTarget = Vector3.Distance(position, target);
                if (toTarget > distance)
                {
                    transform.position = Vector3.MoveTowards(position, target, distance);
                    return;
                }

                // The distance left over carries on toward the next point, so corners do not slow it down
                transform.position = target;
                distance -= toTarget;
                Arrive();
            }
        }

        private void Arrive()
        {
            int lastStop = LastStop;
            int reachedIndex = _targetStop % path.Count;
            int next = _targetStop + _direction;

            if (next < 0 || next > lastStop)
            {
                if (mode == FollowMode.Once || lastStop == 0)
                {
                    _finished = true;
                    next = _targetStop;
                }
                else if (mode == FollowMode.PingPong)
                {
                    _direction = -_direction;
                    next = _targetStop + _direction;
                }
                else if (path.IsClosed)
                {
                    // The last stop is the first point, so the next lap goes on to the second
                    next = 1;
                }
                else
                {
                    _jumpToStart = true;
                    next = 0;
                }
            }

            _targetStop = next;
            bool reachedEnd = _finished;

            // Invoked last, so a handler that restarts the follower or changes its path is not overwritten
            onPointReached.Invoke(reachedIndex);
            if (reachedEnd)
            {
                onEndReached.Invoke();
            }
        }

        private void TurnTowardTarget()
        {
            if (_finished || _jumpToStart || !isActiveAndEnabled || !HasPoints)
            {
                return;
            }

            Vector3 direction = path.GetPosition(TargetIndex) - transform.position;
            if (direction.sqrMagnitude < MinTurnDistance * MinTurnDistance)
            {
                return;
            }

            Quaternion rotation = Quaternion.LookRotation(direction);
            transform.rotation = _snapTurn
                ? rotation
                : Quaternion.RotateTowards(transform.rotation, rotation, turnSpeed * Time.deltaTime);
            _snapTurn = false;
        }
    }
}
