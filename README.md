# Switchback Circuit

Switchback Circuit is an original 3D arcade racing championship. Race five AI drivers over eight laps and three circuits. Brake before sharper turns, draft a rival or drift to recharge nitro, and use the boost on the way out. Finish position earns points toward the series standings.

![Switchback Circuit title](Documentation/Screenshots/01-Title.png)

## Play

Extract the full [Windows package](https://github.com/Shumail-AbdulRehman/switchback-circuit-unity/releases/tag/v1.0.0) and run `SwitchbackCircuit.exe`. On Linux, the local player is `Builds/Linux/SwitchbackCircuit.x86_64`. Choose **Start championship** for all three rounds or choose a single track under **Practice a circuit**.

| Action | Keyboard | Controller |
| --- | --- | --- |
| Accelerate | W or Up | Right trigger |
| Brake / reverse | S or Down | Left trigger |
| Steer | A, D or Left, Right | Left stick |
| Drift | Space while steering | Bottom face button |
| Nitro | Shift | Right bumper |
| Recover to the last checkpoint | R | Select / View |
| Pause / resume | Esc | Start / Menu |

Recovery costs three seconds on your race clock. Pass checkpoints in order, then cross the finish line to count a lap. The series awards 10, 7, 5, 3, 2, and 1 point for first through sixth. A DNF earns zero.

| Round | Circuit | Race |
| --- | --- | --- |
| 1 | Redline Canyon | 2 laps through sandstone sweepers, a long back section, and a tight closing turn |
| 2 | Dockside Rush | 3 laps around freight stacks and industrial chicanes |
| 3 | Northpass Ridge | 3 laps through a longer, narrower alpine circuit |

![A race in Switchback Circuit](Documentation/Screenshots/02-Redline.png)

## Unity source

Open this folder with Unity **6000.6.1f1** and play `Assets/Switchback/Scenes/MainMenu.unity`. The scenes, track data, source, textures, prefabs, and materials are committed. **Switchback → Rebuild Race Scenes** rebuilds them from the editor authoring tools. **Switchback → Build Windows x64** exports the standalone.

- [Printable project report](Documentation/Switchback-Circuit-Project-Report.pdf)
- [Testing](Documentation/Testing.md)
- [Demo and viva guide](Documentation/Viva-Guide.md)
