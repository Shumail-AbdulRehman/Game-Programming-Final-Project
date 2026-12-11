using UnityEngine;

namespace Switchback
{
    [RequireComponent(typeof(Camera))]
    public sealed class ChaseCamera : MonoBehaviour
    {
        [SerializeField] private CarMotor target;
        [SerializeField] private CircuitData track;
        private Camera cameraView;
        private Vector3 velocity;
        private Vector3 look;
        private Vector3 heading;
        private int sample;

        public void Configure(CarMotor player, CircuitData circuit)
        {
            target = player;
            track = circuit;
            sample = circuit.SampleIndex(RaceDirector.GridDistance(0));
        }

        private void Start()
        {
            cameraView = GetComponent<Camera>();
            sample = track.SampleIndex(RaceDirector.GridDistance(0));
            heading = target.transform.forward;
            look = target.transform.position + heading * 9f;
            transform.position = target.transform.position - heading * 7.35f + Vector3.up * 3.7f;
        }

        private void LateUpdate()
        {
            float speed = target.Speed;
            Vector3 position = target.transform.position;
            Vector3 forward = target.transform.forward;
            if ((transform.position - position).sqrMagnitude > 45f * 45f)
            {
                heading = forward;
                transform.position = position - heading * 7.4f + Vector3.up * 3.7f;
                velocity = Vector3.zero;
                sample = track.SampleIndex(RaceDirector.GridDistance(0));
            }
            float step = Time.deltaTime;
            if (step <= 0)
                return;

            heading = Vector3.Slerp(heading, forward, 1f - Mathf.Exp(-step * 6.3f));
            Vector3 goal = position - heading * (7.0f + speed * .022f) + Vector3.up * (3.55f + speed * .015f);
            transform.position = Vector3.SmoothDamp(transform.position, goal, ref velocity, .11f);
            Vector3 focus = position + heading * (7.2f + speed * .077f) + Vector3.up * .54f;
            look = Vector3.Lerp(look, focus, 1f - Mathf.Exp(-step * 7.4f));
            transform.rotation = Quaternion.LookRotation(look - transform.position, Vector3.up);
            float lens = 57f + Mathf.Clamp01(speed / 50f) * 8f + (target.Boosting ? 4.4f : 0f);
            cameraView.fieldOfView = Mathf.Lerp(cameraView.fieldOfView, lens, step * 4f);
        }
    }
}
