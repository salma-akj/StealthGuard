# StealthGuard

First/third-person short stealth game made in Unity. You play a spy who must steal a secret file from an office and reach the exit without being caught by two patrolling guards.

**Authors:** Salma Akjij (GitHub `salma-akj`) and Sara Aitoufel (GitHub `SaraAitoufel`)

**Unity version:** 6000.3.26f1 (Unity 6) - Built-in render pipeline (with the Post Processing package), Input System, AI Navigation

## How to open the project

1. Unzip the archive.
2. Open **Unity Hub** > **Add** > **Add project from disk** and select the unzipped folder (the one that contains `Assets`, `Packages` and `ProjectSettings`).
3. Open it with Unity **6000.3.26f1**. The first import takes a few minutes.
4. Open the scene `Assets/Scenes/MainMenu.unity` and press **Play**. The menu starts **Level 1** (`Office`) or **Level 2** (`Office_Hard`).
   The three scenes are in the Build Settings in this order: `MainMenu`, `Office`, `Office_Hard`.
   

## How to play

1. Sneak in the office and search for the mission file without drawing attention.
2. Locate the **secret file** and press **E** next to it (it glows red).
3. Reach the **exit door** with the file.
4. Avoid the guards. A guard that gets close to you after seeing you catches you: **defeat**.
5. Taking the file and reaching the exit gives the **victory** screen. **R** restarts after a victory or a defeat.

Tips: crouching is almost silent, running is loud, and you can throw a bottle (**G**) to pull a guard away from his route.


## The two levels
 
| | Level 1 - `Office` | Level 2 - `Office_Hard` |
|---|---|---|
| Goal | Steal the secret file, reach the exit | Find the **keycard**, open the **locked door**, steal the file, reach the exit |
| Guards | 2 (`Guard_01` enum brain, `Guard_02` IState brain) | 3 (`Guard_01`, `Guard_02`, `Guard_03`) |
| Layout | Open office with two partitions | New walls and a secret room behind a locked door |
| New mechanics | - | Keycard (`KeyCard`) and door (`LockedDoor`): the door blocks the player, the guards' view and the guards' path (`NavMeshObstacle` with Carve) until the keycard is used |
 
In Level 2, press **E** next to the keycard to take it, then **E** next to the door ("Press E to open the door"). Without the keycard the door says "Locked. You need the keycard."
 
Level 2 guard settings (changed in the scene, the rest comes from the Guard prefab) 
| | Guard_01 | Guard_02 | Guard_03 |
|---|---|---|---|
| View distance / angle | 7 m / 40° | 8 m / 50° | 10 m / 45° |
| Detection time | 1.5 s | 0.9 s | prefab value |
| Hearing multiplier | 0.7 | 0.8 | prefab value |
| Patrol / investigate / chase speed | 1.0 / 1.2 / 2.3 m/s | prefab values | 1.2 m/s patrol |
| Wait at waypoints / search time | 6 s / 7 s | 5 s / 8 s | prefab values |


## Controls

| Key | Action |
|---|---|
| W / S (or ↑ / ↓) | Walk forward / backward |
| A / D (or ← / →) | Turn left / right |
| Left Shift | Run (fast, loud) |
| Left Ctrl | Crouch (slow, almost silent, harder to see) |
| E | Interact (take the file or the keycard, open the door) |
| Esc (menu) / R | R restarts after victory or defeat; Esc frees the mouse cursor |
| G | Throw a bottle (3 bottles) |
| V | Switch first person / third person |
| Mouse | Look around (first person). Esc frees the cursor |
| R | Restart (after victory or defeat) |

## Testing points
 
Each point was checked in the game. Evidence: Console log lines (state changes) and the screenshots / video.
| # | Testing point | How it is implemented | How we tested it | Result |
|---|---|---|---|---|
| 1 | A guard never sees through walls, outside the cone, or beyond the range | `VisionSensor`: distance test, angle test, and a ray from the eyes that any collider on the *Obstacles* layer blocks | Stood behind a partition in front of a guard; stood just beyond the view distance inside the cone; stood at a large angle to the side at a short distance | TO FILL (OK / explain) |
| 2 | Every state change is logged with its reason | `ChangeState(newState, reason)` in `GuardController` and `GuardAI` | Read the Console during a full cycle, e.g. `[Guard_02] Patrol -> Chase: saw player at 8.2 m` | TO FILL |
| 3 | No flicker at the edge of view | Awareness meter: detection time, forget time and a wider cone once the player is spotted (hysteresis) | Stood on the border of the cone and watched the Console: no quick Chase/Search alternation | TO FILL |
| 4 | After 10 s of searching with no contact, the guard returns to patrol | `Search` state with a 10 s timer, then `Return` | Hid after a chase and waited: `Search -> Return` appears after 10 s, then `Return -> Patrol` | TO FILL |
| 5 | A noise outside the hearing radius changes nothing; inside, the guard turns | `NoiseEmitter.Emit(position, radius)` and `HearingSensor` (distance <= radius x hearing multiplier) | Threw a bottle (G) far away (nothing) and close to a guard (Suspicious, he turns) | TO FILL |
| 6 | Two guards answer the same alert without blocking each other | `AlertManager.Alerted` event, random search points, a different `avoidancePriority` per guard | Let one guard chase and watched the other: `Patrol -> Search: alert from Guard_01`; they passed each other in a corridor | TO FILL |
| 7 | (Level 2) The locked door stops the player, the guards' view and the guards' path until the keycard is used | `LockedDoor`: Box Collider, *Obstacles* layer, `NavMeshObstacle` (Carve) | Tried the door without the keycard, then with it; checked that a guard can use it only after it is open | TO FILL |
 
 
## Known bugs and limits
 
- Walking backward plays the normal forward walking animation.
- The IState guard (`GuardAI`) ignores new noises while it is searching or returning to its route, so it can be distracted less easily than the enum guard.
- The two brains do not behave exactly the same: `GuardAI` runs to the last known position before it starts searching, `GuardController` starts searching as soon as it forgets the player.

## The AI

Each guard has two senses and a state machine.

**Vision** (`VisionSensor`). A guard sees the player only if all three tests pass: the player is closer than the **view distance**, inside the **view angle** (measured from the guard's forward direction), and a ray from the guard's eyes (head height, 1.6 m) to the player is not blocked by a wall or furniture (layer *Obstacles*). To avoid flickering at the edge of the cone, the guard needs a short **detection time** before he is sure (awareness fills up), forgets slowly (**forget time**), and the cone is slightly larger once he has spotted the player (hysteresis).

**Hearing** (`NoiseEmitter` + `HearingSensor`). Every step and every thrown bottle emits a noise with a radius. A guard reacts only if he is inside that radius (multiplied by his own *hearing multiplier*).

| Noise | Radius |
|---|---|
| Crouch step | 1.5 m |
| Walk step | 4 m |
| Run step | 9 m |
| Bottle breaking | 10 m |

**States.**

| State | What the guard does | Goes to |
|---|---|---|
| Patrol | Walks between his waypoints, waits and looks around at each one | Suspicious (noise), Chase (sight) |
| Suspicious | Stops and turns toward the noise | Search |
| Chase | Runs to the player's last seen position, updates the path 6–7 times a second | Search (lost sight), caught (player < 1 m) |
| Search | Visits random points around the last known position (`NavMesh.SamplePosition`) for 10 s | Return (time over), Chase (sight) |
| Return | Walks back to the nearest waypoint of his route | Patrol |

Every state change is written in the Console with its reason, for example `[Guard_02] Patrol -> Chase: saw player at 8.2 m`.

**Alert** (`AlertManager`). When a guard starts chasing, he warns the others. Guards that are not chasing go and search the place where the player was seen (`[Guard_02] Patrol -> Search: alert from Guard_01`). An alert cooldown of 1 s avoids spam.

### The two guards

| | Guard_01 | Guard_02 |
|---|---|---|
| Brain | `GuardController` (enum + switch) | `GuardAI` (state classes + `IState`) |
| Route | West side of the office | East side of the office |
| Patrol speed | 1.2 m/s | 1.5 m/s |
| Investigate speed | 1.8 m/s | 2.0 m/s |
| Chase speed | 2.6 m/s | 3.0 m/s |
| Wait at waypoints | 2.5 s | 1.5 s |
| View distance / angle | 12 m / 50° | 10 m / 60° |
| Detection time / forget time | 0.6 s / 1.5 s | 0.4 s / 2.0 s |
| Hearing multiplier | 1.0 | 1.3 |

The Spy walks at 1.6 m/s and runs at 3.5 m/s, so running always beats a guard in a straight line.

## Enum + switch vs IState

| | Enum + switch (`GuardController`) | State classes (`GuardAI` + `IState`) |
|---|---|---|
| Structure | One class, one `switch` that handles every state | One class per state (`PatrolState`, `ChaseState`...) with `Enter`, `Tick`, `Exit` |
| Files | 1 big file (about 550 lines) | 8 small files (`IState`, `GuardStateMachine`, `GuardAI` and 5 states) |
| Adding a state | Add an enum value and edit every `switch` | Write a new class and connect it where it is entered |
| Shared data | Plain private fields, easy to reach | Must be exposed through a context object (`GuardAI`) |
| Cleaning up when leaving a state | Easy to forget, the code is spread out | `Exit()` is in the state itself |
| Readability | Simple and quick for 5 states, grows messy | Clearer for each state, but more jumping between files |
| Debugging | Everything is in one place | Each state can be read and tested on its own |

Conclusion: the enum version was faster to write and is fine for a small number of states. The IState version is cleaner to extend, at the price of more files and a shared context object.
##  Screenshots & Gameplay

### Main Environment
![Main Environment](Screenshots/main-environment.png)

### Stealth Gameplay — Undetected
![Stealth Gameplay](Screenshots/guard-patrol.png)

### Guard Patrol
![Guard Patrol](Screenshots/guard-patrol.png)

### Guard Chase — Spotted!
![Guard Chase](Screenshots/guard-chase.png)

### Mission Complete
![Mission Complete](Screenshots/victory.png)

### Mission Failed
![Mission Failed](Screenshots/defeat.png)

---

##  Characters

### Player Character — Spy
![Spy Character](Screenshots/spy-character.png)

### Guard Character
![Guard Character](Screenshots/guard-character.png)
## Project Level

**Level 2 – Advanced (Approfondissement)**

StealthGuard is a Level 2 Unity project that applies the concepts learned during the course and introduces more advanced game development techniques.

The project includes:

- **AI Navigation (NavMesh):** Guards navigate through the office and follow patrol routes.
- **Finite State Machines:** Guards have different states: Patrol, Suspicious, Chase, Search, and Return.
- **Vision System:** Guards detect the player using a field of view, detection distance, and raycasts to check obstacles.
- **Hearing System:** Guards can hear sounds made by the player, such as footsteps and thrown bottles.
- **Guard Communication:** Both guards can share alerts and react to the same event.
- **Stealth Mechanics:** The player can crouch, run, hide, and distract guards using bottles.

These features make StealthGuard an advanced project that demonstrates the use of AI, physics, C# scripting, and gameplay systems in Unity.

## Screenshots – Level 2 Features

### 1. Secret File Searching
The player explores the office and searches for the secret file.

![Secret File Searching](https://github.com/salma-akj/StealthGuard/raw/main/Screenshots/secret-file-searching.png)
### 2. Level Transition – Level 1 to Level 2

After completing the first level, the player reaches the Mission Complete screen. The Next Level button allows the player to continue to the second level.

![Level 1 to Level 2 Transition](Screenshots/level-transition.webp)
### 3. Red Keycard Interaction
The player approaches the red keycard and can collect it by pressing E.

![Red Keycard Interaction](https://github.com/salma-akj/StealthGuard/raw/main/Screenshots/keycard-interaction.webp)

### 4. Guard Chase
The guards detect the player and activate their chase behavior.

![Guards Chasing Player](https://github.com/salma-akj/StealthGuard/raw/main/Screenshots/guard-spotted-chasing.webp)

### 5. Mission Complete
The player successfully completes the mission and reaches the exit.

![Mission Complete](https://github.com/salma-akj/StealthGuard/raw/main/Screenshots/mission-complete.png)

### 6. Mission Failed
The player gets caught by the guards and the mission ends.

![Mission Failed](https://github.com/salma-akj/StealthGuard/raw/main/Screenshots/mission-failed-caught.png)
## 🎬 Game Demo

Watch the gameplay demonstration of **StealthGuard** (both levels) !

▶️ **[Watch StealthGuard – Game Demo](https://drive.google.com/file/d/1kScd7GHy3djy1JG1jkHB0F5yaISVvHCe/view?usp=sharing)**

The video shows:
- The main menu and the two levels.
- Player movement, crouching, running and the first / third person camera.
- Guard patrol, vision, noise and bottle distraction.
- Chase, search, return to patrol and the alert between guards.
- Level 2: keycard, locked door, secret file and exit.
- Victory and defeat screens.
