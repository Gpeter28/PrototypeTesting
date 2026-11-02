using UnityEngine;

namespace Peter28.System.FPSSystem
{
    public sealed class FpsHealth : MonoBehaviour
    {
        public float MaxHealth = 100f;
        public float RegenerationDelay = 4f;
        public float RegenerationPerSecond;
        private float lastDamage = float.NegativeInfinity;

        public float Health { get; private set; }
        public bool IsDead { get; private set; }
        public event global::System.Action Died;
        public event global::System.Action<float> Damaged;

        private void Awake()
        {
            ResetHealth();
        }

        private void Update()
        {
            if (!IsDead && Time.time - lastDamage >= RegenerationDelay)
            {
                Health = Mathf.Min(MaxHealth, Health + RegenerationPerSecond * Time.deltaTime);
            }
        }

        public void Damage(float amount)
        {
            if (IsDead || amount <= 0f)
            {
                return;
            }
            lastDamage = Time.time;
            Health = Mathf.Max(0f, Health - amount);
            Damaged?.Invoke(amount);
            if (Health <= 0f)
            {
                IsDead = true;
                Died?.Invoke();
            }
        }

        public void ResetHealth()
        {
            Health = MaxHealth;
            IsDead = false;
            lastDamage = float.NegativeInfinity;
        }
    }
}
