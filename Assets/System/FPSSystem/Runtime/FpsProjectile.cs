using UnityEngine;

namespace Peter28.System.FPSSystem
{
    public sealed class FpsProjectile : MonoBehaviour
    {
        public Vector3 Velocity;
        public float Damage = 8f;
        public Transform Owner;
        private float age;

        private void Update()
        {
            age += Time.deltaTime;
            Vector3 movement = Velocity * Time.deltaTime;
            if (Physics.SphereCast(transform.position, 0.07f, movement.normalized, out RaycastHit hit,
                movement.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                if (Owner == null || !hit.transform.IsChildOf(Owner))
                {
                    FpsMotor player = hit.collider.GetComponentInParent<FpsMotor>();
                    if (player != null)
                    {
                        player.GetComponent<FpsHealth>().Damage(Damage);
                    }
                    Destroy(gameObject);
                    return;
                }
            }
            transform.position += movement;
            if (age > 3f)
            {
                Destroy(gameObject);
            }
        }
    }
}
