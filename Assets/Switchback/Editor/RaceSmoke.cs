using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Switchback.Editor
{
    [InitializeOnLoad]
    public static class RaceSmoke
    {
        private const string Active = "Switchback.Test.Active";
        private const string Passed = "Switchback.Test.Passed";
        private static Keyboard keyboard;
        private static Gamepad gamepad;
        private static int assertions;

        static RaceSmoke() => EditorApplication.playModeStateChanged += Lifecycle;

        [MenuItem("Switchback/Run Race and Championship Checks")]
        public static void Run()
        {
            SessionState.SetBool(Active, true);
            SessionState.SetBool(Passed, false);
            EditorSceneManager.OpenScene("Assets/Switchback/Scenes/MainMenu.unity");
            EditorApplication.EnterPlaymode();
        }

        private static void Lifecycle(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Active, false))
                return;
            if (state == PlayModeStateChange.EnteredPlayMode)
                Verify();
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(Active);
                if (Application.isBatchMode)
                    EditorApplication.Exit(SessionState.GetBool(Passed, false) ? 0 : 1);
            }
        }

        private static async void Verify()
        {
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var focus = settings.editorInputBehaviorInPlayMode;
            string error = null;
            Application.logMessageReceived += Capture;
            assertions = 0;

            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                keyboard = InputSystem.AddDevice<Keyboard>();
                gamepad = InputSystem.AddDevice<Gamepad>();
                await Frames(5);
                VerifyCheckpointRules();
                await Press(Key.Enter);
                await Scene(Championship.Tracks[0]);

                for (int round = 0; round < Championship.Tracks.Length; round++)
                {
                    RaceDirector race = UnityEngine.Object.FindAnyObjectByType<RaceDirector>();
                    Check(race.Track.Round == round && race.Grid.Length == 6, $"Round {round + 1} loads a full six-car grid.");
                    await Until(() => race.Running, "Starting lights");
                    if (round == 0)
                        await VerifyDriverControls(race);
                    await DriveRace(race);
                    await Scene("Results");
                    Check(Championship.HasResult && !Championship.Dnf && Championship.Round == round,
                        $"Round {round + 1} finishes all its laps through normal input.");
                    Check(Championship.Time > 10f && Championship.BestLap > 10f && Championship.Order.Distinct().Count() == 6,
                        $"Round {round + 1} records race time, best lap and six unique positions.");
                    Debug.Log($"[Switchback race] {race.Track.Title}: P{Championship.Position}, {Championship.Time:F2}s, best {Championship.BestLap:F2}s, total {Championship.Points(0)} points");
                    if (round < 2)
                    {
                        Click("Next round");
                        await Scene(Championship.Tracks[round + 1]);
                    }
                }

                Check(Championship.Standings().Sum(Championship.Points) == 84,
                    "The standings retain points from all three races.");
                Check(Championship.Points(0) > 0, "The live driver earned championship points.");
                Click("New championship");
                await Scene(Championship.Tracks[0]);
                var retry = UnityEngine.Object.FindAnyObjectByType<RaceDirector>();
                Check(Championship.Points(0) == 0 && retry.Player.Progress.CompletedLaps == 0 && !Championship.HasResult,
                    "A new championship resets race and standings state.");
                Check(error == null, error ?? "No game errors occurred in the three-race playthrough.");
                Debug.Log($"[Switchback smoke] PASS — {assertions} assertions.");
                SessionState.SetBool(Passed, true);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Switchback smoke] FAIL — {ex}");
            }
            finally
            {
                Application.logMessageReceived -= Capture;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(gamepad);
                Time.timeScale = 1f;
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = focus;
                EditorApplication.ExitPlaymode();
            }

            void Capture(string condition, string trace, LogType type)
            {
                if (trace.Contains("UnityEditor.Search.SearchDatabase"))
                    return;
                if (error == null && type is LogType.Error or LogType.Exception or LogType.Assert)
                    error = condition;
            }
        }

        private static void VerifyCheckpointRules()
        {
            const string asset = "Assets/Switchback/Tracks/01-Redline.asset";
            CircuitData track = AssetDatabase.LoadAssetAtPath<CircuitData>(asset);
            Check(track.Laps == 2 && track.Length > 750f && track.GateCount >= 10,
                "The first circuit has two full laps and ordered checkpoints.");
            var progress = new RaceProgress(track, -7f, track.Position(-7f));
            progress.Update(track.Position(5f), 1f);
            Check(progress.CompletedLaps == 0 && progress.NextGate == 1, "Crossing the line from the grid gives no lap.");
            float where = track.GateDistance(1);
            Vector3 outside = track.Position(where) + track.Right(where) * (track.HalfWidth + 2f);
            Vector3 direction = track.Direction(where);
            progress.Update(outside - direction * 3f, 2f);
            progress.Update(outside + direction * 3f, 3f);
            Check(progress.MissedGate && progress.NextGate == 1, "Passing a checkpoint outside its corridor cannot advance it.");
            progress.ResetAt(-7f, track.Position(-7f));
            Check(progress.GatePasses == 0 && progress.CompletedLaps == 0,
                "Recovery does not manufacture checkpoint or lap credit.");
        }

        private static async Task VerifyDriverControls(RaceDirector race)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            float diagnosticsAt = race.TimeElapsed + 1f;
            await Until(() =>
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                if (race.TimeElapsed > diagnosticsAt)
                {
                    diagnosticsAt += 3f;
                    var throttle = race.Player.Car.GetComponent<PlayerDriver>().Command.Throttle;
                    Debug.Log($"[Switchback drive] Keyboard W={keyboard.wKey.isPressed} throttle={throttle:F3} speed={race.Player.Car.Speed:F3} time={race.TimeElapsed:F3} rb={race.Player.Car.Body.position} transform={race.Player.Car.transform.position} ai={race.Grid[1].Car.Speed:F1}");
                }
                return race.Player.Car.Speed > 6.5f;
            }, "Keyboard throttle");
            Check(race.Player.Car.Speed > 6.5f, "Keyboard throttle accelerates the Rigidbody.");
            float charge = race.Player.Car.Nitro;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
            await Until(() => race.Player.Car.Nitro < charge - .035f, "Nitro consumption");
            Check(race.Player.Car.Boosting, "Shift engages nitro and drains its charge.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Press(Key.Escape);
            Check(race.Paused, "Escape pauses the race.");
            float stopped = race.TimeElapsed;
            await Frames(10);
            Check(race.TimeElapsed == stopped, "A paused race keeps its elapsed time.");
            Click("Resume race");
            await Frames(4);
            Check(!race.Paused && Time.timeScale == 1f, "Resume restores game and physics time.");

            float old = race.OfficialTime;
            var original = race.Player.Progress.NextGate;
            await Press(Key.R);
            Check(race.OfficialTime - old >= 3f && race.Player.Progress.NextGate == original,
                "Recovery returns to the route, charges three seconds and preserves checkpoint credit.");
        }

        private static async Task DriveRace(RaceDirector race)
        {
            int lastLap = 0;
            float lastMeters = -50f;
            float stuck = 0f;
            float lastTime = race.TimeElapsed;
            Time.timeScale = 9f;
            try
            {
                await Until(() =>
                {
                    if (race.Ended)
                        return true;

                    RaceProgress progress = race.Player.Progress;
                    CarMotor motor = race.Player.Car;
                    float elapsed = race.TimeElapsed - lastTime;
                    lastTime = race.TimeElapsed;
                    if (progress.OrderDistance > lastMeters + 1.0f)
                    {
                        stuck = 0f;
                        lastMeters = progress.OrderDistance;
                    }
                    else
                        stuck += elapsed;

                    if (lastLap != progress.CompletedLaps)
                    {
                        lastLap = progress.CompletedLaps;
                        Debug.Log($"[Switchback drive] Lap {lastLap} at {race.TimeElapsed:F1}s, P{race.Position}.");
                    }

                    CircuitData track = race.Track;
                    float distance = progress.Distance;
                    float spd = motor.Speed;
                    float aim = distance + 10f + spd * .39f;
                    Vector3 goal = track.Position(aim) - motor.transform.position;
                    goal.y = 0f;
                    float angle = Vector3.SignedAngle(motor.transform.forward, goal, Vector3.up);
                    float curvature = Mathf.Abs(Vector3.SignedAngle(track.Direction(distance + 4),
                        track.Direction(distance + 41f), Vector3.up));
                    float target = Mathf.Lerp(46f, 18f, Mathf.Clamp01(curvature / 89f));
                    if (Mathf.Abs(angle) > 39f)
                        target = Mathf.Min(target, 17.5f);
                    float steering = Mathf.Clamp(angle / 23f, -.99f, .99f);
                    float brake = Mathf.Clamp01((spd - target - 1f) / 9f);
                    float throttle = brake > 0 ? 0 : Mathf.Clamp((target - spd) / 5f, .19f, 1f);
                    var state = new GamepadState
                    {
                        leftStick = new Vector2(steering, 0f),
                        rightTrigger = throttle,
                        leftTrigger = brake
                    };
                    state = state.WithButton(GamepadButton.RightShoulder,
                        curvature < 12f && Mathf.Abs(angle) < 10f && spd > 22f && brake < .05f);
                    state = state.WithButton(GamepadButton.Select, stuck > 4f || progress.MissedGate);
                    if (stuck > 4f)
                    {
                        Debug.Log($"[Switchback drive] Recovery near {distance:F1}m, gate {progress.NextGate}.");
                        stuck = 0f;
                        lastMeters = progress.OrderDistance - 3f;
                    }
                    InputSystem.QueueStateEvent(gamepad, state);
                    return false;
                }, $"Completing {race.Track.Title}", 85);
            }
            finally
            {
                InputSystem.QueueStateEvent(gamepad, new GamepadState());
                Time.timeScale = 1f;
            }
        }

        private static void Click(string label) => GameObject.Find(label).GetComponent<Button>().onClick.Invoke();

        private static async Task Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames(6);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames(6);
        }

        private static Task Frames(int count)
        {
            int deadline = Time.frameCount + count;
            return Until(() => Time.frameCount >= deadline, $"{count} frames");
        }

        private static async Task Scene(string scene)
        {
            await Until(() => SceneManager.GetActiveScene().name == scene, $"Loading {scene}");
            await Frames(5);
        }

        private static Task Until(Func<bool> ready, string description, double seconds = 13)
        {
            var task = new TaskCompletionSource<bool>();
            double end = EditorApplication.timeSinceStartup + seconds;
            EditorApplication.update += Tick;
            return task.Task;

            void Tick()
            {
                try
                {
                    if (ready())
                    {
                        EditorApplication.update -= Tick;
                        task.SetResult(true);
                    }
                    else if (EditorApplication.timeSinceStartup >= end)
                        throw new TimeoutException(description);
                }
                catch (Exception error)
                {
                    EditorApplication.update -= Tick;
                    task.SetException(error);
                }
            }
        }

        private static void Check(bool condition, string text)
        {
            if (!condition)
                throw new InvalidOperationException(text);
            Debug.Log($"[Switchback smoke] {++assertions:00} {text}");
        }
    }
}
