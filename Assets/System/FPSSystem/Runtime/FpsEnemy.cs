using UnityEngine;
using UnityEngine.AI;

namespace Peter28.System.FPSSystem
{
    [RequireComponent(typeof(NavMeshAgent), typeof(FpsHealth))]
    public sealed class FpsEnemy : MonoBehaviour
    {
        public FpsMotor Target;
        public Transform Muzzle;
        public Renderer Visor;
        public Material IdleMaterial;
        public Material AlertMaterial;
        public Material ProjectileMaterial;
        public float DetectionRange = 35f;
        public float AttackRange = 22f;
        public float ShotInterval = 1.25f;
        public float ProjectileSpeed = 19f;
        public float Damage = 8f;
        private NavMeshAgent agent;
        private float nextDecision;
        private float fireAt = float.PositiveInfinity;
        private bool windingUp;
        private float nextAttack;
        private Vector3 home;
        private float strafeSeed;
        private Vector3 lastSeen;
        private float seenAt = float.NegativeInfinity;

        public FpsHealth Health { get; private set; }
        public string State { get; private set; } = "PATROL";
        public int ShotsFired { get; private set; }

        private void Awake()
        {
            Health = GetComponent<FpsHealth>();
            agent = GetComponent<NavMeshAgent>();
            home = transform.position;
            strafeSeed = Random.Range(0f, 100f);
            nextAttack = Time.time + Random.Range(1f, 2f);
            Health.Died += OnDeath;
        }

        private void Update()
        {
            if (Target == null || !Target.InputEnabled || Health.IsDead || !agent.isOnNavMesh)
            {
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                }
                return;
            }
            agent.isStopped = false;
            Vector3 eye = transform.position + Vector3.up * 1.55f;
            Vector3 target = Target.transform.position + Vector3.up * 1.1f;
            Vector3 difference = target - eye;
            float distance = difference.magnitude;
            bool visible = distance < DetectionRange && !Physics.Linecast(eye, target, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (visible)
            {
                lastSeen = Target.transform.position;
                seenAt = Time.time;
            }
            if (Time.time >= nextDecision)
            {
                nextDecision = Time.time + 0.3f;
                if (visible)
                {
                    State = distance <= AttackRange ? "ATTACK" : "CHASE";
                    if (distance > 11f)
                    {
                        agent.SetDestination(lastSeen);
                    }
                    else
                    {
                        Vector3 flank = transform.position + transform.right * Mathf.Sin(Time.time * 0.6f + strafeSeed) * 3f;
                        if (NavMesh.SamplePosition(flank, out NavMeshHit sample, 3f, NavMesh.AllAreas))
                        {
                            agent.SetDestination(sample.position);
                        }
                    }
                }
                else if (Time.time - seenAt < 5f)
                {
                    State = "SEARCH";
                    agent.SetDestination(lastSeen);
                }
                else
                {
                    State = "PATROL";
                    if (!agent.pathPending && agent.remainingDistance < 1f)
                    {
                        Vector3 point = home + new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-6f, 6f));
                        if (NavMesh.SamplePosition(point, out NavMeshHit sample, 5f, NavMesh.AllAreas))
                        {
                            agent.SetDestination(sample.position);
                        }
                    }
                }
            }
            if (visible)
            {
                Vector3 facing = new Vector3(difference.x, 0f, difference.z);
                if (facing.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), Time.deltaTime * 8f);
                }
            }
            if (visible && distance <= AttackRange && Time.time >= nextAttack && !windingUp)
            {
                windingUp = true;
                fireAt = Time.time + 0.45f;
            }
            if (windingUp && Time.time >= fireAt)
            {
                windingUp = false;
                nextAttack = Time.time + ShotInterval;
                if (visible)
                {
                    Shoot(target);
                }
            }
            if (Visor != null)
            {
                Visor.sharedMaterial = windingUp ? AlertMaterial : IdleMaterial;
            }
        }

        private void Shoot(Vector3 target)
        {
            Vector3 origin = Muzzle.position;
            Vector3 direction = (target + Random.insideUnitSphere * 0.4f - origin).normalized;
            GameObject bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bullet.name = "Enemy bolt";
            Destroy(bullet.GetComponent<Collider>());
            bullet.transform.position = origin + direction * 0.4f;
            bullet.transform.localScale = new Vector3(0.12f, 0.12f, 0.25f);
            bullet.transform.rotation = Quaternion.LookRotation(direction);
            bullet.GetComponent<Renderer>().sharedMaterial = ProjectileMaterial;
            FpsProjectile projectile = bullet.AddComponent<FpsProjectile>();
            projectile.Owner = transform;
            projectile.Velocity = direction * ProjectileSpeed;
            projectile.Damage = Damage;
            ShotsFired++;
        }

        private void OnDeath()
        {
            State = "DOWN";
            agent.enabled = false;
            Collider[] colliders = GetComponentsInChildren<Collider>();
            foreach (Collider collider in colliders)
            {
                collider.enabled = false;
            }
            transform.rotation *= Quaternion.Euler(0f, 0f, 75f);
            Destroy(gameObject, 1.5f);
        }

        private void OnDestroy()
        {
            if (Health != null)
            {
                Health.Died -= OnDeath;
            }
        }
    }
}
