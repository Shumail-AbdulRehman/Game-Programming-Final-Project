# Switchback Circuit demo and viva

**Introduction.** Switchback Circuit is a 3D arcade racer built in Unity and C#. It has three distinct circuits, six cars per grid, a championship points table, and a practice mode. Rivals adjust their steering and speed based on the shape of the track. The player can draft or drift to earn nitro, then boost past a rival.

| Area | What to show |
| --- | --- |
| Driving and physics | Accelerate, brake, turn and drift. Explain grip, forward and sideways velocity, Rigidbody collisions and timed recovery. |
| AI, tracks and checkpoint logic | Show the map of each circuit and one rival navigating a turn. Explain look-ahead targeting, curvature-based speed planning, and the ordered checkpoint system. |
| UI, audio and verification | Show the countdown, live order, tachometer, minimap, nitro meter and results. Explain series points and how the campaign and builds were tested. |

Use the team members' actual names and contributions in the presentation.

## Questions to practice

- **How does a rival know where to go?** It projects onto a centreline and targets a point farther ahead. The target moves farther away at speed. Drivers reduce target speed when the path turns sharply and adjust lateral position to pass cars ahead.
- **How do you stop shortcut laps?** Each racer must cross the next expected checkpoint plane in the correct direction and within the road's lateral bounds before the course grants credit. Crossing the finish without the intervening checkpoints cannot count.
- **What makes drifting work?** The simulation separates velocity along the car from sideways velocity. The handbrake reduces sideways grip and increases yaw while turning, so the line opens up. Sliding at speed charges nitro.
- **Why use a Rigidbody?** It allows barriers and other cars to respond through physical car-to-car and barrier contacts along the driving plane. The script supplies arcade driving forces in fixed steps while Unity resolves the contacts.
- **What happens after a crash or missed gate?** The player can press R to return to the last legal checkpoint. The race clock adds three seconds and checkpoint credit remains unchanged.
- **What is the win condition?** The series winner has the most points across three rounds. Tied points are resolved by the final race order. The player can finish the campaign below first and see their series position.
