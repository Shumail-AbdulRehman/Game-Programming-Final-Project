using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Switchback.Editor
{
    [InitializeOnLoad]
    public static class RaceSmoke
    {
        private const string Active = "Switchback.Test.Active";
        private const string Passed = "Switchback.Test.Passed";
        private static DriverInput testInput;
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
            string error = null;
            Application.logMessageReceived += Capture;
            RaceDirector.EditorTestInput = () => testInput;
            testInput = default;
            assertions = 0;

            try
            {
                await Frames(5);
                if (Environment.GetCommandLineArgs().Contains("-switchback-check-dnf"))
                {
                    await VerifyTimeout();
                    Check(error == null, error ?? "No game errors occurred in the timeout and retry test.");
                    Debug.Log($"[Switchback smoke] PASS — {assertions} timeout and retry assertions.");
                    SessionState.SetBool(Passed, true);
                    return;
                }
                VerifyCheckpointRules();
                Click("Start championship");
                await Scene(Championship.Tracks[0]);

                for (int round = 0; round < Championship.Tracks.Length; round++)
                {
                    RaceDirector race = UnityEngine.Object.FindAnyObjectByType<RaceDirector>();
                    Check(race.Track.Round == round && race.Grid.Length == 6, $"Round {round + 1} loads a full six-car grid.");
                    await Until(() => race.Running, "Starting lights");
                    Check(race.Grid.All(entry => entry.Car.isActiveAndEnabled), "All drivers remain active after the countdown.");
                    if (round == 0)
                        await VerifyDriverControls(race);
                    await DriveRace(race);
                    await Scene("Results");
                    Check(Championship.HasResult && !Championship.Dnf && Championship.Round == round,
                        $"Round {round + 1} finishes all its laps through the driving pipeline.");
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
                RaceDirector.EditorTestInput = null;
                Time.timeScale = 1f;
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

        private static async Task VerifyTimeout()
        {
            Click("Start championship");
            await Scene(Championship.Tracks[0]);
            Time.timeScale = 16f;
            await Until(() => SceneManager.GetActiveScene().name == "Results", "Idle driver reaches race timeout", 35);
            Time.timeScale = 1f;
            await Frames(5);
            Check(Championship.Dnf && Championship.Points(0) == 0, "Timing out produces DNF and awards the driver no points.");
            Click("Retry race");
            await Scene(Championship.Tracks[0]);
            var retry = UnityEngine.Object.FindAnyObjectByType<RaceDirector>();
            Check(!Championship.HasResult && retry.Player.Progress.CompletedLaps == 0, "Retry opens a fresh copy of the same race.");
            Check(Enumerable.Range(0, 6).Sum(Championship.Points) == 0, "Retry removes all round points before the new attempt.");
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
            testInput = new DriverInput(0, 1, 0, false, false);
            await Until(() => race.Player.Car.Speed > 6.5f, "Acceleration");
            Check(race.Player.Car.Speed > 6.5f, "Throttle accelerates the physical body.");
            float charge = race.Player.Car.Nitro;
            testInput = new DriverInput(0, 1, 0, false, true);
            await Until(() => race.Player.Car.Nitro < charge - .035f, "Nitro consumption");
            Check(race.Player.Car.Boosting, "Nitro engages and drains its charge.");
            testInput = default;
            race.TogglePause();
            Check(race.Paused, "The race can be paused.");
            float stopped = race.TimeElapsed;
            await Frames(10);
            Check(race.TimeElapsed == stopped, "A paused race keeps its elapsed time.");
            Click("Resume race");
            await Frames(4);
            Check(!race.Paused && Time.timeScale == 1f, "Resume restores game and physics time.");

            float old = race.OfficialTime;
            var original = race.Player.Progress.NextGate;
            race.RecoverPlayer();
            Check(race.OfficialTime - old >= 2.99f && race.Player.Progress.NextGate == original,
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
                    Vector3 goal = track.Position(aim) - motor.Position;
                    goal.y = 0f;
                    float angle = Vector3.SignedAngle(motor.Heading, goal, Vector3.up);
                    float curvature = Mathf.Abs(Vector3.SignedAngle(track.Direction(distance + 4),
                        track.Direction(distance + 41f), Vector3.up));
                    float target = Mathf.Lerp(46f, 18f, Mathf.Clamp01(curvature / 89f));
                    if (Mathf.Abs(angle) > 39f)
                        target = Mathf.Min(target, 17.5f);
                    float steering = Mathf.Clamp(angle / 23f, -.99f, .99f);
                    float brake = Mathf.Clamp01((spd - target - 1f) / 9f);
                    float throttle = brake > 0 ? 0 : Mathf.Clamp((target - spd) / 5f, .19f, 1f);
                    bool nitro = curvature < 12f && Mathf.Abs(angle) < 10f && spd > 22f && brake < .05f;
                    testInput = new DriverInput(steering, throttle, brake, false, nitro);
                    if (stuck > 4f || progress.MissedGate)
                        race.RecoverPlayer();
                    if (stuck > 4f)
                    {
                        Debug.Log($"[Switchback drive] Recovery near {distance:F1}m, gate {progress.NextGate}.");
                        stuck = 0f;
                        lastMeters = progress.OrderDistance - 3f;
                    }
                    return false;
                }, $"Completing {race.Track.Title}", 85);
            }
            finally
            {
                testInput = default;
                Time.timeScale = 1f;
            }
        }

        private static void Click(string label) => GameObject.Find(label).GetComponent<Button>().onClick.Invoke();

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
