using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class CitadelEnemyAttack
    {
        private const float ChargeLength = 5.2f;
        private const float ChargeSpeed = 12f;
        private const float SlamRadius = 2.25f;
        private static readonly Color ChargeColor = new Color(1f, .79f, .18f);
        private static readonly Color SlamColor = new Color(1f, .37f, .15f);

        private readonly DemoGame game;
        private readonly EnemyAgent enemy;
        private readonly bool heavy;
        private SpriteRenderer marker;
        private Vector2 chargeDirection;
        private float windup;
        private float chargeRemaining;
        private float recovery;
        private float cooldown = .45f;

        internal Vector2 AimDirection
        {
            get
            {
                return chargeDirection;
            }
        }

        // Frames 6-8 coil for the attack, 9-11 carry the weapon through and settle.
        internal int PoseFrame
        {
            get
            {
                if (windup > 0)
                {
                    float remaining = windup / (heavy ? .95f : .62f);
                    return remaining > .68f ? 6 : remaining > .32f ? 7 : 8;
                }
                if (chargeRemaining > 0)
                {
                    return chargeRemaining > ChargeLength * .65f ? 9 : 10;
                }
                if (recovery > 0)
                {
                    float remaining = recovery / (heavy ? .85f : .55f);
                    return remaining > .82f ? 9 : remaining > .55f ? 10 : 11;
                }
                return -1;
            }
        }

        public bool WindingUp
        {
            get
            {
                return windup > 0;
            }
        }

        public CitadelEnemyAttack(DemoGame owner, EnemyAgent attacker, bool isHeavy)
        {
            game = owner;
            enemy = attacker;
            heavy = isHeavy;
        }

        // Returns true while the special attack owns movement and replaces contact damage.
        public bool Tick(Vector2 targetOffset, float deltaTime)
        {
            if (windup > 0)
            {
                windup = Mathf.Max(0, windup - deltaTime);
                Color tint = heavy ? SlamColor : ChargeColor;
                tint.a = .7f + .3f * Mathf.Cos(windup * 22);
                marker.color = tint;
                if (windup <= 0)
                {
                    marker.enabled = false;
                    if (heavy)
                    {
                        Slam();
                        Recover();
                    }
                    else
                    {
                        chargeRemaining = ChargeLength;
                        if (game.Feedback != null)
                        {
                            game.Feedback.Dash(enemy.Position, chargeDirection);
                        }
                        else
                        {
                            game.Pulse(enemy.Position, ChargeColor, .9f);
                        }
                    }
                }
                return true;
            }
            if (chargeRemaining > 0)
            {
                Charge(deltaTime);
                return true;
            }
            if (recovery > 0)
            {
                recovery -= deltaTime;
                return true;
            }
            cooldown -= deltaTime;
            float triggerRange = heavy ? SlamRadius - .35f : ChargeLength;
            if (cooldown > 0 || targetOffset.sqrMagnitude > triggerRange * triggerRange)
            {
                return false;
            }

            chargeDirection = targetOffset.sqrMagnitude > .0001f ? targetOffset.normalized : Vector2.left;
            windup = heavy ? .95f : .62f;
            ShowMarker();
            game.Sound(heavy ? 190 : 580, .12f, .065f);
            return true;
        }

        private void ShowMarker()
        {
            if (!marker)
            {
                var ring = game.impactPrefab.GetComponentInChildren<SpriteRenderer>();
                marker = Object.Instantiate(ring, enemy.transform);
                marker.name = heavy ? "Slam warning" : "Charge warning";
                marker.sortingOrder = 0;
            }
            var markerTransform = marker.transform;
            if (heavy)
            {
                markerTransform.localPosition = Vector3.zero;
                markerTransform.localScale = Vector3.one * (SlamRadius * 2);
                marker.color = SlamColor;
            }
            else
            {
                markerTransform.localPosition = chargeDirection * (ChargeLength * .5f);
                markerTransform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(chargeDirection.y, chargeDirection.x) * Mathf.Rad2Deg);
                markerTransform.localScale = new Vector3(ChargeLength, 1.1f, 1);
                marker.color = ChargeColor;
            }
            marker.enabled = true;
        }

        private void Slam()
        {
            Vector2 center = enemy.Position;
            if (game.Feedback != null)
            {
                game.Feedback.Slam(center, SlamRadius);
            }
            else
            {
                game.Pulse(center, SlamColor, SlamRadius * 2);
            }
            game.Sound(110, .2f, .1f);
            if ((game.Player.Position - center).sqrMagnitude <= SlamRadius * SlamRadius)
            {
                game.Player.Damage(18);
            }
            if (!game.supportDirector)
            {
                return;
            }
            var allies = game.supportDirector.Allies;
            for (int i = allies.Count - 1; i >= 0; i--)
            {
                var ally = allies[i];
                if (ally && ally.Alive && (ally.Position - center).sqrMagnitude <= SlamRadius * SlamRadius)
                {
                    ally.TakeDamage(18);
                }
            }
        }

        private void Charge(float deltaTime)
        {
            float step = Mathf.Min(chargeRemaining, ChargeSpeed * deltaTime);
            Vector2 start = enemy.Position;
            Vector2 end = game.battlefield.ClampEnemy(start + chargeDirection * step, enemy.Radius);
            chargeRemaining -= step;
            enemy.transform.position = end;
            float reach = enemy.Radius + .35f;
            Vector2 segment = end - start;
            bool hit = CrossesTarget(start, segment, game.Player.Position, reach);
            if (hit)
            {
                game.Player.Damage(14);
            }
            if (!enemy.HuntsKnight && game.supportDirector)
            {
                var allies = game.supportDirector.Allies;
                for (int i = allies.Count - 1; i >= 0; i--)
                {
                    var ally = allies[i];
                    if (ally && ally.Alive && CrossesTarget(start, segment, ally.Position, reach))
                    {
                        ally.TakeDamage(14);
                        hit = true;
                    }
                }
            }
            if (hit || chargeRemaining <= 0 || (end - start).sqrMagnitude < step * step * .25f)
            {
                Recover();
            }
        }

        private static bool CrossesTarget(Vector2 start, Vector2 segment, Vector2 target, float reach)
        {
            float lengthSquared = segment.sqrMagnitude;
            float along = lengthSquared > 0 ? Mathf.Clamp01(Vector2.Dot(target - start, segment) / lengthSquared) : 0;
            return (target - (start + segment * along)).sqrMagnitude <= reach * reach;
        }

        private void Recover()
        {
            chargeRemaining = 0;
            recovery = heavy ? .85f : .55f;
            cooldown = heavy ? 2.4f : 2.9f;
        }
    }
}
