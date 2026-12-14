# Changelog

## 1.0.0 (not released yet)

First release.

- `WaypointPath` component: points relative to its GameObject, so the path moves, rotates and scales with it; optionally closed. `Count`, `GetPosition`, `GetLocalPosition` and `IsClosed` from code.
- Scene view handles: drag a point, Ctrl to snap, click to select it and get axis arrows with the Move tool, Esc to deselect. Undo, prefab overrides and several paths at once.
- `WaypointFollower` component: moves an object along a path at a constant speed, carrying the distance left over at each point on to the next. Once, Loop and PingPong modes on open and closed paths, turning toward the next point, `PointReached` and `EndReached` events.
- Deactivating a follower's GameObject starts its path over, so it works with object pools; disabling only the component pauses it.
- Sample scene: three cubes follow an open zigzag, a path they walk back and forth, and a closed loop.
- Edit mode and play mode tests.
- Requires Unity 6 (6000.0) or newer.
