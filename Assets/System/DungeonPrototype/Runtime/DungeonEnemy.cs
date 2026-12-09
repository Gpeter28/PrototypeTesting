using Peter28.System.SkillSystem;
using UnityEngine;

namespace Peter28.System.DungeonPrototype
{
    internal sealed class DungeonEnemy : MonoBehaviour, ISkillHitReceiver
    {
        private DungeonRun run;
        private float health;
        private bool boss;
        private float nextStrike;
        private float strikeAt;
        private float slowUntil;
        private float tintUntil;
        private Renderer surface;
        private MaterialPropertyBlock tint;
        private Color baseColor;

        public void Initialize(DungeonRun owner, bool isBoss)
        {
            run = owner;
            boss = isBoss;
            health = boss ? 145f : 52f;
            nextStrike = Time.time + 0.8f;
            surface = GetComponent<Renderer>();
            tint = new MaterialPropertyBlock();
            surface.GetPropertyBlock(tint);
            baseColor = tint.GetColor("_BaseColor");
        }

        private void Update()
        {
            if (run == null || !run.Fighting || health <= 0f)
            {
                return;
            }
            float now = Time.time;
            Color target = now < tintUntil ? Color.white : now < slowUntil ? DungeonVfx.Ice : baseColor;
            tint.SetColor("_BaseColor", target);
            surface.SetPropertyBlock(tint);

            Vector3 delta = run.PlayerPosition - transform.position;
            delta.y = 0f;
            Vector3 floor = new Vector3(transform.position.x, 0.14f, transform.position.z);
            float reach = boss ? 2.05f : 1.31f;
            if (strikeAt > 0f)
            {
                if (now >= strikeAt)
                {
                    strikeAt = 0f;
                    nextStrike = now + (boss ? 1.10f : 0.83f);
                    run.Effects.Arc(floor, reach, 0f, 360f, DungeonVfx.Danger, 0.16f, 0.3f, 1.12f);
                    run.Effects.Burst(floor, DungeonVfx.Danger, reach, boss ? 10 : 6);
                    if (delta.sqrMagnitude <= reach * reach)
                    {
                        run.Hurt(boss ? 20f : 8f);
                    }
                }
                return;
            }
            float windupDistance = reach - 0.18f;
            if (delta.sqrMagnitude > windupDistance * windupDistance)
            {
                float slow = now < slowUntil ? 0.6f : 1f;
                transform.position += Vector3.ClampMagnitude(delta, (boss ? 2f : 2.65f) * Time.deltaTime * slow);
            }
            else if (now >= nextStrike)
            {
                float windup = boss ? 0.68f : 0.42f;
                strikeAt = now + windup;
                run.Effects.Arc(floor, reach, 0f, 360f, DungeonVfx.Danger, boss ? 0.115f : 0.075f, windup, 1f);
                run.Effects.Arc(floor, reach * 0.29f, 0f, 360f, DungeonVfx.Danger, 0.085f, windup, 3.4f);
            }
        }

        public void ReceiveSkillHit(SkillCaster source, SkillHitFrame hit, float damage)
        {
            if (health <= 0f || !run.Fighting)
            {
                return;
            }
            bool frost = run.IsFrostHit(source);
            if (frost)
            {
                slowUntil = Time.time + 1.6f;
            }
            health -= damage;
            tintUntil = Time.time + 0.085f;
            Color color = frost ? DungeonVfx.Ice : DungeonVfx.Brass;
            Vector3 impact = new Vector3(transform.position.x, 0.48f, transform.position.z);
            run.Effects.Burst(impact, color, boss ? 1.12f : 0.75f, 6);
            if (health <= 0f)
            {
                run.Effects.Arc(impact, 0.54f, 0f, 360f, color, 0.13f, 0.37f, 2.5f);
                gameObject.SetActive(false);
                run.EnemyDown();
                Destroy(gameObject);
            }
        }
    }
}
