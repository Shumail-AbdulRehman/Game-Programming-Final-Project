# Switchback Circuit
## Final semester project | Game Programming Using Unity

### Introduction

Switchback Circuit is a 3D arcade racing game built in Unity and C#. One player races five AI rivals over three full circuits. The objective is to earn the most championship points over eight laps. Practice lets the player learn any track separately.

### Objective and controls

Redline Canyon is a two-lap opening round. Dockside Rush and Northpass Ridge are three-lap rounds with progressively longer and more technical layouts. A racer earns 10, 7, 5, 3, 2, or 1 point based on finishing place. A DNF earns zero. The final race order breaks a series points tie.

| Keyboard | Action |
| --- | --- |
| W or Up | Accelerate |
| S or Down | Brake, then reverse |
| A/D or Left/Right | Steer |
| Space while turning | Drift |
| Shift | Use charged nitro |
| R | Recover to the last checkpoint with a three-second time penalty |
| Esc | Pause or resume |

A gamepad can steer with the left stick, accelerate and brake with the triggers, drift with the lower face button, and boost with the right bumper.

### Screenshots

![Switchback Circuit title screen](Screenshots/01-Title.png)

![Redline Canyon race](Screenshots/02-Redline.png)

![Dockside Rush race](Screenshots/03-Dockside.png)

![Northpass Ridge race](Screenshots/04-Northpass.png)

### C# implementation

| Script | Responsibility |
| --- | --- |
| CarMotor | Fixed-step acceleration, braking, yaw, lateral grip, boost, vehicle animation and collision feedback. |
| PlayerDriver | Named actions for keyboard and controller input. |
| RivalDriver | Speed-sensitive target selection, corner speed planning, a passing offset, and stuck detection. |
| CircuitData | Uniformly sampled closed path, pose sampling, nearest-track projection and checkpoint locations. |
| RaceProgress | Ordered forward gate crossing, lap validation, race order distance and finish timing. |
| RaceDirector | Six-car lineup, countdown, racing state, pause, draft checks, recovery, finish and DNF. |
| Championship | Round selection, practice, awarding points, rolling back completed scores when retrying a race, and standings. |
| ChaseCamera, Minimap and RaceScreen | Camera following, visual route and rival positions, and race/navigation UI. |

### Gameplay, physics and animation

All six cars use a dynamic Rigidbody2D with a box collider in the driving plane. The visible cars and barriers are rendered in 3D. Planar barrier colliders resolve collisions along the road. The player can collide with rivals and barriers, with impact sound feedback. The rigidbodies stay on the flat arcade driving plane. The model can bank independently from its collider, and the wheel hubs visibly roll and steer. Drifting leaves tyre marks, requires forward motion and a steering angle, and recharges nitro. Getting close behind a moving rival generates a slipstream and also recharges nitro.

Checkpoints store positions and directions sampled from the circuit. A racer must cross the current checkpoint forward and within the road corridor. RaceProgress accepts checkpoints in order and starts a new lap only after a valid return across the line. Pressing R recovers the car shortly after its last validated gate. It preserves lap progress and adds three seconds to the race clock.

### Course requirements

| Requirement | Evidence |
| --- | --- |
| Functional game and at least three scenes | Original 3D racer with MainMenu, three playable circuit scenes, and Results. |
| One controllable player and five interactive objects | One player, five racing opponents, and real barriers on all tracks. |
| Five C# scripts and three reusable prefabs | Separate input, physics, AI, checkpoints, race director, standings, camera and UI. Car, race flag, checkpoint board and safety bollard prefabs. |
| Two input actions and two collision interactions | Seven named actions. Car-to-car and car-to-barrier collision responses. |
| Rigidbody and collider physics | Dynamic planar car bodies, box hitboxes and static barriers under the 3D presentation. |
| Two animations and two sound effects | Rotating wheels, steering pivots, body banking and tyre trails. Engine, countdown, start, lap, finish, impact and recovery audio. |
| Four UI elements and five mechanics | Position, laps, race time, minimap, nitro, speed, live order and pause. Throttle, steering, brake/reverse, drift, nitro, drafting, checkpoints, recovery, and tournament points. |
| Win, fail, challenge and restart | Series standings, track timeouts/DNF, rival AI, pause restart, next race and new championship. |
| Windows export | Standalone Windows x64 executable, player libraries and game data in one ZIP. |

### Complex Computing Problem Characteristics

| CCPC | Problem or challenge | Implemented solution | Evidence |
| --- | --- | --- | --- |
| CCPC2 — Depth of Analysis Required | One AI driver needs to follow differently shaped tracks, slow for sharper turns and pass slower cars without a hand-scripted route for each opponent. | A sampled closed path supplies a speed-dependent lookahead. Heading differences set corner speed. A lateral target offset provides passing lanes. | CircuitData, RivalDriver and the three course geometries. |
| CCPC3 — Depth of Knowledge Required | Arcade grip, boost, dynamic car collisions and checkpoint geometry must work together without awarding shortcut laps. | Separate longitudinal and lateral velocity in fixed-step planar physics. Detect directed checkpoint crossings numerically, require lateral bounds, and preserve validated state during recovery. | CarMotor, RaceProgress, authored barriers, and the crossing tests. |
| CCPC8 — Interdependence | Race timing, AI, rank, results and championship points must stay consistent when a driver completes a race, times out, or retries. | Keep each driver's lap state separate from the race director and series state. Award points once and reverse the award on a completed round retry. | RaceDirector, Championship, Results and the campaign test log. |

### Testing and submission

The Unity test driver completed all eight laps in about 5 minutes 15 seconds of race time, finished first in all three rounds, and earned 30 points. All 26 championship checks and four timeout and retry checks passed. The Linux standalone was driven on all three tracks. The Windows executable was driven in Redline Canyon under Wine. A native Windows playthrough remains pending. See the [test record](Testing.md) for platform and input coverage. The source repository contains the scripts, scenes, prefabs, original assets and development history. The packaged Windows game runs independently of the Unity editor. [Private source repository](https://github.com/Shumail-AbdulRehman/switchback-circuit-unity)

### Credits

The circuits, sports car models, roadside scenery, synthesized effects and interface were made for Switchback Circuit. OpenAI image generation was used for the title illustration. Barlow Condensed and IBM Plex Mono are distributed under their included SIL Open Font License notices. [Barlow](https://github.com/jpt/barlow) · [IBM Plex](https://github.com/IBM/plex)
