using UnityEngine;

namespace Switchback
{
    public sealed class RivalDriver
    {
        private readonly int id;
        private float stallTime;
        private float lane;
        private float avoidLane;
        private float nextChoice;

        public RivalDriver(int driver) => id = driver;

        public bool NeedsRecovery => stallTime > 2.8f;

        public DriverInput Decide(CircuitData track, RaceDirector.Entry racer, RaceDirector.Entry[] grid, float time)
        {
            var car = racer.Car;
            float speed = car.Speed;
            float distance = racer.Progress.Distance;
            float targetDist = distance + 9.6f + speed * .36f;
            Vector3 forward = car.transform.forward;

            if (time >= nextChoice)
            {
                nextChoice = time + .40f + id * .035f;
                avoidLane = 0f;
                foreach (var rival in grid)
                {
                    if (ReferenceEquals(racer, rival))
                        continue;

                    Vector3 delta = rival.Car.transform.position - car.transform.position;
                    float front = Vector3.Dot(delta, forward);
                    float side = Vector3.Dot(delta, car.transform.right);
                    if (front > 1.4f && front < 15f && Mathf.Abs(side) < 3.5f)
                        avoidLane = side > .32f ? -2.5f : 2.5f;
                }
            }

            float preferred = (id - 3) * .43f + Mathf.Sin(distance * .014f + id * 2.41f) * .67f + avoidLane;
            lane = Mathf.MoveTowards(lane, preferred, Time.fixedDeltaTime * 2.45f);
            Vector3 turnTarget = track.Position(targetDist) + track.Right(targetDist) * lane;
            Vector3 toTarget = turnTarget - car.transform.position;
            toTarget.y = 0;
            float angle = Vector3.SignedAngle(forward, toTarget, Vector3.up);
            float steer = Mathf.Clamp(angle / 30f, -1f, 1f);
            float curvature = Mathf.Abs(Vector3.SignedAngle(track.Direction(distance + 7f),
                track.Direction(distance + 45f), Vector3.up));
            float corner = Mathf.Clamp01(curvature / 92f);
            float pace = Mathf.Lerp(36.6f + id * .69f, 15.8f + id * .30f, corner);
            if (Mathf.Abs(angle) > 46f)
                pace = Mathf.Min(16f, pace);
            float brake = Mathf.Clamp01((speed - pace - 1.8f) / 8f);
            float throttle = brake > 0f ? 0f : Mathf.Clamp((pace - speed) / 5f, .14f, 1f);
            stallTime = speed < 3.6f ? stallTime + Time.fixedDeltaTime : 0f;
            return new DriverInput(steer, throttle, brake, false, false);
        }

        public void Recovered()
        {
            stallTime = 0f;
            avoidLane = 0f;
        }
    }
}
