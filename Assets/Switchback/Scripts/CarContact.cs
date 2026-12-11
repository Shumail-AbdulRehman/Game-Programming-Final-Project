using UnityEngine;

namespace Switchback
{
    public sealed class CarContact : MonoBehaviour
    {
        public CarMotor Owner { private get; set; }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (Owner != null)
                Owner.Impact(collision.relativeVelocity.magnitude);
        }
    }
}
