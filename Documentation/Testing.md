# Switchback Circuit verification

The Unity test runner exercises the physics loop and the championship against the real scenes. It supplies steering, throttle and brake commands to the same fixed-step driving code used by the player. The test follows the track under physics and must cross every checkpoint. It neither teleports for lap credit nor edits points to reach the next round.

The script checks the start grid, throttle, nitro charge, pause and resume, recovery penalty, rejection of missed checkpoints, race completion, standings, and a fresh championship. Run **Switchback → Run Race and Championship Checks** in the editor. Batch invocation:

```bash
Unity -batchmode -nographics -projectPath "/path/to/switchback-circuit" \
  -executeMethod Switchback.Editor.RaceSmoke.Run -logFile race-tests.log
```

Do not pass `-quit` to the test runner. It exits after returning from Play Mode.

## Championship result

All 26 championship checks passed. Four more assertions covered DNF and retry. A driver that timed out earned zero points, and retry reloaded the same circuit and rolled back its points. Run the batch command with `-switchback-check-dnf` to repeat these four checks. The test driver finished first in each round and earned all 30 available winner's points. The test followed the actual sampled tracks and used the race state to evaluate checkpoints and qualify for the next round.

| Circuit | Laps | Official race time | Best lap |
| --- | ---: | ---: | ---: |
| Redline Canyon | 2 | 1:06.54 | 0:29.92 |
| Dockside Rush | 3 | 1:54.57 | 0:37.23 |
| Northpass Ridge | 3 | 2:13.73 | 0:43.64 |

See the [assertion log](Play-Mode-Results.txt) for the individual checks.

## Standalone checks

The Linux x64 player opened the title and each practice track. Keyboard throttle accelerated the live car in Redline, Dockside, and Northpass, and stopping to pause froze the on-screen race. The published gameplay screenshots come from this standalone player. A Northpass run reached 109 km/h in close traffic and showed the slipstream filling the nitro meter.

The Windows x64 export reached the title, opened Redline Canyon, and responded to the keyboard under Wine. A native Windows machine remains necessary for a full platform-specific playthrough. The ZIP container passed integrity verification.

## Submission

Give the instructor access to the private repository, publish the [showcase draft](LinkedIn-Draft.md) with a gameplay capture, and share both links. Test the Windows archive natively before submission.
