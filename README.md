# Unity Waypoints

[![Unity 6000.0+](https://img.shields.io/badge/Unity-6000.0%2B-000000?logo=unity&logoColor=white)](#tested-with)
[![Latest release](https://img.shields.io/github/v/release/Omerrgn/unity-waypoints?label=release)](https://github.com/Omerrgn/unity-waypoints/releases)
[![MIT license](https://img.shields.io/github/license/Omerrgn/unity-waypoints)](LICENSE)

Straight-line paths for Unity that you edit with handles in the Scene view, and a component that moves objects along them.

![The sample scene with gizmos on: an orange cube runs along an open zigzag and starts over at its first point, a blue cube goes back and forth along a shallow V, and a green cube circles a closed hexagon.](docs/images/sample.gif)

A `WaypointPath` holds a list of points. You place them by dragging handles in the Scene view or by typing them into the Inspector. A `WaypointFollower` moves an object from point to point at a constant speed, turns it to face where it is going, and tells you when it reaches a point or the end.

- **Edit in the Scene view.** Drag a point to move it, click it to get axis arrows, with Undo, prefab overrides and several paths selected at once.
- **Points move with the object.** They are stored relative to the path's GameObject, so moving, rotating or scaling it moves the whole path, in Edit mode and during play.
- **Three ways to follow:** stop at the end, start over, or go back and forth, on open paths and on closed loops.
- **Exact speed.** No "close enough" threshold: the follower never slows down at corners, skips a point at high speed or jitters around one.
- **Events** for each point reached and for the end, usable from the Inspector or from code.
- **Works with object pools:** deactivating a follower makes it start the path over.
- **Installs from the Package Manager**, comes with a sample scene and tests.

[Türkçe özet aşağıda.](#türkçe)

## When it helps

Enemies walking a fixed road in a tower defence game, guards on a patrol route, a moving platform, a camera flying along a set path: anything that moves along a route you lay out yourself, made of straight lines.

It is not the right tool for curved paths or for finding a way around obstacles. Unity has packages for both; see [How it compares to Splines and NavMesh](#how-it-compares-to-splines-and-navmesh).

## Installation

In Unity, open **Window → Package Manager**, click the **+** button, choose **Install package from git URL** and paste:

```
https://github.com/Omerrgn/unity-waypoints.git?path=/Packages/com.omerrgn.waypoints
```

Unity installs only the package itself, not the rest of this repository. To stay on a particular version, append its tag to the address, for example `#v1.0.0`.

If you prefer the classic import window, download `Waypoints-<version>.unitypackage` from the [Releases](https://github.com/Omerrgn/unity-waypoints/releases) page and double-click it, or use **Assets → Import Package → Custom Package**. It puts the scripts and the sample under `Assets/Waypoints`. Use either this or the Package Manager, not both, or the same scripts end up in the project twice.

## Quick start

1. Create an empty GameObject and add a **Waypoint Path** component.
2. Add points with the **+** button of its **Points** list. Each new point starts where the previous one is; drag the red spheres in the Scene view to place them.
3. Tick **Closed** if the last point should connect back to the first.
4. Add a **Waypoint Follower** to the object that should move, drag the path into its **Path** field and press Play.

To give a path to objects you spawn, set `Path` from code. Setting it starts the follower from the beginning of the new path:

```csharp
using Omerrgn.Waypoints;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private WaypointFollower enemyPrefab;
    [SerializeField] private WaypointPath road;

    public void Spawn()
    {
        WaypointFollower enemy = Instantiate(enemyPrefab);
        enemy.Path = road;
        enemy.EndReached.AddListener(() => Destroy(enemy.gameObject)); // reached the base
    }
}
```

## Editing paths in the Scene view

Select the path's GameObject and every point shows a red sphere with its number next to it.

- **Drag a sphere** to move the point. It moves on a plane facing the camera, so in an angled view its height changes too.
- **Hold Ctrl** (Cmd on macOS) while dragging to move in steps of the Scene view's increment snap setting. **Hold Ctrl and Shift** to drop the point onto the collider under the mouse.
- **Click a sphere** to select the point; it turns yellow. With the Move tool (W) the selected point gets axis arrows, which follow the Global/Local setting in the toolbar, so you can move it along one axis without changing its height. The GameObject's own Move arrows are hidden meanwhile, because the first point often sits right on top of them. Press **Esc** to deselect the point and get them back.
- The **Points** list in the Inspector shows the same points as numbers, relative to the GameObject.

Every change can be undone, is saved as a prefab override when the path is part of a prefab instance, and works with several paths selected at once.

## How it works

**The path.** Points are stored in the path GameObject's local space and turned into world positions with `transform.TransformPoint` whenever they are read. That is why the path moves, rotates and scales with its GameObject, and why it can be a child of another object, for example a moving ship that carries its own patrol route.

**The follower.** Every frame the follower has `speed × Time.deltaTime` units to travel. It moves toward its current target with `Vector3.MoveTowards`. When it reaches the target, the distance left over in that frame carries on toward the next point, so a fast follower can pass several points in one frame and none is ever skipped. The path is read again every frame, so a follower keeps to its path while the path's GameObject moves.

What happens at the end depends on **Mode** and on whether the path is closed:

| Mode | Open path | Closed path |
|---|---|---|
| **Once** | Stops at the last point. | Goes around once and stops back at the first point. |
| **Loop** | Jumps back to the first point and starts over. | Keeps going around. |
| **PingPong** | Turns back at each end. | Goes around once, then around once the other way. |

`EndReached` is raised when a Once follower stops. A path with a single point stops the follower there in every mode.

## API

| Member | What it does |
|---|---|
| `WaypointPath.Count` | Number of points. |
| `WaypointPath.GetPosition(index)` | World position of a point. |
| `WaypointPath.GetLocalPosition(index)` | Position of a point relative to the path's GameObject, as shown in the Inspector. |
| `WaypointPath.IsClosed` | Whether the last point connects back to the first. Can be set from code. |
| `WaypointFollower.Path` | The path to follow. Setting it starts the follower from the beginning. |
| `WaypointFollower.Speed` | Units per second, never negative. |
| `WaypointFollower.Mode` | `FollowMode.Once`, `Loop` or `PingPong`. |
| `WaypointFollower.TargetIndex` | Index of the point the follower is moving to, or -1 without a path. |
| `WaypointFollower.IsFinished` | True once a Once follower has stopped at the end. |
| `WaypointFollower.Restart()` | Starts the path over. |
| `WaypointFollower.PointReached` | `UnityEvent<int>`, raised with the index of each point reached. |
| `WaypointFollower.EndReached` | `UnityEvent`, raised when the follower stops at the end. |

`GetPosition` and `GetLocalPosition` throw an `ArgumentOutOfRangeException` for an index outside `0` to `Count - 1`.

The follower's other settings are in the Inspector: **Start At First Point** (on: jump to the first point when starting; off: walk there from where the object is), **Face Movement** (turn the object's forward axis toward the point it is moving to) and **Turn Speed** in degrees per second.

## Using it with an object pool

Deactivating a follower's GameObject makes it start the path over the next time it is active, which is what a pool does when it takes an object back. Disabling only the `WaypointFollower` component pauses it instead, for example while an enemy is stunned.

With [Unity Object Pool](https://github.com/Omerrgn/unity-object-pool), add a `PooledObject` component to the enemy prefab and, in the follower's **On End Reached** event, call `PooledObject.Release`. An enemy that reaches the end then goes back into the pool on its own. Give each enemy its path when you take it out:

```csharp
WaypointFollower enemy = enemyPool.Get().GetComponent<WaypointFollower>();
enemy.Path = road;
```

The two packages do not depend on each other.

## Good to know

- Paths are straight lines between points. For curves, see [Splines](#how-it-compares-to-splines-and-navmesh).
- The follower moves the Transform directly. It does not use physics, a Rigidbody or a NavMeshAgent, and it does not avoid obstacles. If the object has a Rigidbody, make it kinematic.
- Loop on an open path jumps from the last point back to the first. If the follower should walk back instead, close the path or use PingPong.
- The follower raises its events after it has updated itself, so a handler can safely release it to a pool, give it a new path or destroy it.
- A follower without a path, or with an empty one, logs one warning and stays where it is.
- When the follower jumps to the first point (at the start, or with Loop on an open path), it faces the next point at once instead of turning at Turn Speed, so an enemy taken from a pool does not spin in place.

## How it compares to Splines and NavMesh

Unity's [Splines](https://docs.unity3d.com/Packages/com.unity.splines@latest) package (`SplineContainer` and `SplineAnimate`) draws curved paths and does much more besides. For characters that should find their own way around obstacles there is NavMesh (`NavMeshAgent`).

This repository does not try to replace either. It is a small alternative for straight-line routes: set up in the Inspector, edited with handles, and short enough to read in a few minutes.

## The sample

The package comes with a sample scene. In the Package Manager, select **Waypoints**, open its **Samples** tab and click **Import** next to **Three Paths**. Unity copies the sample into `Assets/Samples/Waypoints/<version>/Three Paths`.

Open `WaypointSample.unity` from there and press Play. Three cubes follow three paths: an open zigzag with Loop, a shallow V with PingPong, and a closed hexagon with Loop. A small nose on each cube shows which way it is facing. The paths are gizmos, so they show in the Scene view, and in the Game view when its **Gizmos** button is on. The cubes and the ground use the default material of whichever render pipeline your project has, Built-in, URP or HDRP.

Select a path while the game runs and drag its points: the cube follows the new route.

## Running the tests

The package has edit mode tests for the path and the editor, and play mode tests for the follower: the order of points, leftover distance at corners, every mode on open and closed paths, pausing and restarting, turning, moving paths and event handlers. To run them, open this repository as a Unity project, then **Window → General → Test Runner**, and **Run All** on the **EditMode** and **PlayMode** tabs.

The handles in the Scene view need a mouse and are not covered by the tests.

## Tested with

Requires Unity 6 (6000.0) or newer. Developed and tested with Unity 6000.3.20f1 and the Built-in Render Pipeline; the scripts do not depend on a render pipeline.

## Türkçe

Unity için düz çizgili yollar ve bu yolları izleyen bir bileşen. Bir GameObject'e **Waypoint Path** eklenir, noktalar Inspector'daki listeye eklenip Scene görünümünde tutamaçlarla sürüklenir. Noktalar objeye göre tutulduğu için obje taşınınca, döndürülünce ya da ölçeklenince yol da onunla gider. Yürüyecek objeye **Waypoint Follower** eklenip yol atanır; obje noktadan noktaya sabit hızla gider, gittiği yöne döner ve her noktada ve sonda olay (event) çağırır.

Üç mod var: **Once** sonda durur, **Loop** baştan başlar (kapalı yolda dönmeye devam eder, açık yolda ilk noktaya atlar), **PingPong** uçlarda geri döner. Objeyi kapatmak (havuzun yaptığı gibi) yolu baştan başlatır, yalnızca bileşeni kapatmak duraklatır; bu yüzden obje havuzlarıyla olduğu gibi çalışır.

Kurulum için Unity'de **Window → Package Manager** penceresini açın, **+** düğmesinden **Install package from git URL** seçeneğini seçip yukarıdaki adresi yapıştırın. Örnek sahneyi aynı pencerede paketin **Samples** sekmesinden alabilirsiniz. Klasik içe aktarma penceresini tercih ederseniz Releases sayfasından `.unitypackage` dosyasını indirip çift tıklayın; ikisinden yalnızca birini kullanın.

Ayrıntılar yukarıdaki İngilizce bölümlerde.

## License

[MIT](LICENSE)
