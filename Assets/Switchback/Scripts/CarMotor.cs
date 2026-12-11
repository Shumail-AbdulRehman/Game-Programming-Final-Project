using UnityEngine;

namespace Switchback
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class CarMotor : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private Transform[] wheels;
        [SerializeField] private Transform[] steeringPivots;
        [SerializeField] private TrailRenderer[] skid;
        [SerializeField] private AudioSource engine;
        [SerializeField] private AudioSource effects;
        [SerializeField] private AudioClip impact;
        private Rigidbody body;
        private float steering;
        private float wheelSpin;
        private float collisionCooldown;

        public Rigidbody Body => body;
        public float Speed => body.linearVelocity.magnitude;
        public float ForwardSpeed => Vector3.Dot(body.linearVelocity, transform.forward);
        public float Nitro { get; private set; } = .52f;
        public bool Boosting { get; private set; }
        public bool Sliding { get; private set; }
        public bool IsPlayer { get; private set; }
        public float LastImpact { get; private set; }

        public void Configure(Transform model, Transform[] rollers, Transform[] steering, TrailRenderer[] rubber,
            AudioSource motor, AudioSource bank, AudioClip crash)
        {
            visual = model;
            wheels = rollers;
            steeringPivots = steering;
            skid = rubber;
            engine = motor;
            effects = bank;
            impact = crash;
        }

        private void Awake() => body = GetComponent<Rigidbody>();

        public void MarkPlayer()
        {
            IsPlayer = true;
            engine.spatialBlend = 0f;
            engine.Play();
        }

        public void Drive(DriverInput command, bool offroad, bool draft, float maxSpeed, bool allowReverse)
        {
            float dt = Time.fixedDeltaTime;
            Vector3 forward = transform.forward;
            Vector3 right = transform.right;
            Vector3 velocity = body.linearVelocity;
            float along = Vector3.Dot(velocity, forward);
            float across = Vector3.Dot(velocity, right);
            float speedLimit = offroad ? 18f : maxSpeed;

            Sliding = command.Drift && Mathf.Abs(command.Steer) > .10f && along > 10f;
            Boosting = IsPlayer && command.Boost && Nitro > .01f && along > 6f && !offroad;
            if (Boosting)
            {
                Nitro = Mathf.Max(0f, Nitro - dt * .26f);
                speedLimit += 11f;
            }
            else if (IsPlayer)
            {
                float earned = (Sliding && Mathf.Abs(across) > 1.2f ? .22f : 0f) + (draft ? .16f : .021f);
                Nitro = Mathf.Min(1f, Nitro + earned * dt);
            }

            if (command.Brake > .05f)
            {
                float target = allowReverse ? -8.5f : 0f;
                float rate = along > .75f ? 25f : 8.2f;
                along = Mathf.MoveTowards(along, target, command.Brake * rate * dt);
            }
            else if (command.Throttle > .05f)
            {
                float rate = Boosting ? 17f : Mathf.Lerp(13.4f, 7.3f, Mathf.Clamp01(along / speedLimit));
                along = Mathf.MoveTowards(along, speedLimit, command.Throttle * rate * dt);
            }
            else
                along = Mathf.MoveTowards(along, 0f, (offroad ? 10f : 4f) * dt);

            if (Sliding)
                along = Mathf.MoveTowards(along, 0f, dt * 3.8f);

            steering = Mathf.MoveTowards(steering, command.Steer, dt * (IsPlayer ? 6.6f : 11f));
            float speedWeight = Mathf.Clamp01(Mathf.Abs(along) / 5f);
            float yaw = Mathf.Lerp(107f, 73f, Mathf.Clamp01(Mathf.Abs(along) / 45f));
            if (Sliding)
                yaw *= 1.35f;
            float motion = Mathf.Sign(along);
            body.MoveRotation(body.rotation * Quaternion.Euler(0f, steering * yaw * speedWeight * motion * dt, 0f));

            float grip = Sliding ? 2.15f : offroad ? 4f : 11f;
            across = Mathf.Lerp(across, 0f, 1f - Mathf.Exp(-grip * dt));
            body.linearVelocity = forward * along + right * across;
        }

        public void Halt()
        {
            body.linearVelocity = Vector3.zero;
            Boosting = false;
            Sliding = false;
        }

        public void ResetAt(Vector3 point, Quaternion direction)
        {
            body.position = point;
            body.rotation = direction;
            transform.SetPositionAndRotation(point, direction);
            Halt();
            foreach (var trail in skid)
                trail.Clear();
        }

        private void Update()
        {
            float kmSpeed = ForwardSpeed;
            wheelSpin += kmSpeed * (Mathf.Rad2Deg / .43f) * Time.deltaTime;
            foreach (Transform wheel in wheels)
                wheel.localRotation = Quaternion.Euler(wheelSpin, 0f, 0f);
            foreach (Transform wheel in steeringPivots)
                wheel.localRotation = Quaternion.Euler(0f, steering * 24f, 0f);

            float roll = -steering * Mathf.Min(1f, Speed / 27f) * (Sliding ? 5f : 3f);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.Euler(0f, 0f, roll), Time.deltaTime * 9);
            engine.pitch = .61f + Mathf.Abs(kmSpeed) * .033f + (Boosting ? .12f : 0f);
            engine.volume = IsPlayer ? .24f + Mathf.Clamp01(Speed / 38f) * .13f : 0f;
            foreach (TrailRenderer mark in skid)
                mark.emitting = Sliding && Speed > 11f;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!IsPlayer || Time.time < collisionCooldown || collision.relativeVelocity.magnitude < 3.7f)
                return;
            LastImpact = Time.time;
            collisionCooldown = Time.time + .20f;
            effects.PlayOneShot(impact, Mathf.Clamp(collision.relativeVelocity.magnitude * .038f, .18f, .68f));
        }
    }
}
