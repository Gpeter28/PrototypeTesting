using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class CitadelCombatFeedback : MonoBehaviour
    {
        public const int PoolCapacity = 128;

        private readonly CitadelFeedbackMote[] motes = new CitadelFeedbackMote[PoolCapacity];
        private readonly Sprite[] marks = new Sprite[8];
        private readonly global::System.Random variation = new global::System.Random(1471);
        private DemoGame game;
        private int nextMote;

        public int ActiveCount { get; private set; }

        public void Initialize(DemoGame owner)
        {
            game = owner;
            var atlas = Resources.Load<Texture2D>("StoneOath/CombatMarks");
            int cell = atlas.width / 4;
            for (int i = 0; i < marks.Length; i++)
            {
                var rect = new Rect(i % 4 * cell, (1 - i / 4) * cell, cell, cell);
                marks[i] = Sprite.Create(atlas, rect, new Vector2(.5f, .5f), cell, 0, SpriteMeshType.FullRect);
                marks[i].name = ((CitadelMark)i).ToString();
            }

            for (int i = 0; i < motes.Length; i++)
            {
                var slot = new GameObject("Impact mark " + i);
                slot.transform.SetParent(transform, false);
                var renderer = slot.AddComponent<SpriteRenderer>();
                renderer.enabled = false;
                motes[i].Renderer = renderer;
            }
        }

        public void Loose(Vector2 position, Vector2 direction)
        {
            direction = Unit(direction);
            Emit(CitadelMark.Bowstring, position, direction * .65f, Angle(direction), .41f, .105f);
        }

        public void ArrowImpact(Vector2 position, Vector2 direction)
        {
            direction = Unit(direction);
            Emit(CitadelMark.Flash, position, Vector2.zero, Angle(direction), .42f, .105f);
            Sparks(position, direction, 3);
        }

        public void Hurt(Vector2 position, Vector2 direction)
        {
            direction = Unit(direction);
            Emit(CitadelMark.Flash, position, direction * .35f, Angle(direction) + 25f, .58f, .16f);
        }

        public void Slash(Vector2 position, Vector2 direction, bool heavy = false)
        {
            direction = Unit(direction);
            float scale = heavy ? 1.65f : 1f;
            Emit(CitadelMark.Slash, position - direction * .16f, direction * 1.45f,
                Angle(direction) - 19f, scale, .16f, spin: 235f, endScale: .7f);
            Sparks(position, direction, heavy ? 3 : 1);
        }

        public void Dash(Vector2 position, Vector2 direction)
        {
            direction = Unit(direction);
            Vector2 feet = position + Vector2.down * .21f;
            for (int i = 0; i < 3; i++)
            {
                Vector2 drift = ShotPattern.Rotate(-direction, Range(-23f, 23f));
                Emit(CitadelMark.Dust, feet + drift * (.12f * i), drift * Range(.55f, 1.65f),
                    Range(-22f, 22f), Range(.37f, .56f), .33f, endScale: 1.5f, opacity: .7f);
            }
        }

        public void Defeat(Vector2 position, Vector2 direction, float radius)
        {
            direction = Unit(direction);
            float size = Mathf.Clamp(radius * 1.75f, .65f, 1.15f);
            Vector2 kick = direction * .55f;
            Emit(CitadelMark.ShieldLeft, position, kick + new Vector2(-1.3f, 1.95f), 12f,
                size, .39f, spin: 185f, gravity: 10f, endScale: .68f);
            Emit(CitadelMark.ShieldRight, position, kick + new Vector2(1.15f, 1.45f), -8f,
                size, .37f, spin: -190f, gravity: 10f, endScale: .65f);
            Emit(CitadelMark.Dust, position + Vector2.down * .19f, Vector2.down * .2f,
                Range(-15f, 15f), size, .34f, endScale: 1.45f, opacity: .72f);
        }

        public void Slam(Vector2 center, float radius)
        {
            int count = 8;
            float offset = Range(0f, 45f);
            for (int i = 0; i < count; i++)
            {
                Vector2 ray = ShotPattern.Rotate(Vector2.right, offset + i * 360f / count + Range(-8f, 8f));
                Vector2 edge = center + ray * (radius * Range(.38f, .54f));
                Emit(CitadelMark.Dust, edge, ray * (radius * 1.25f), Angle(ray), Range(.68f, .92f),
                    .43f, endScale: 1.42f, opacity: .67f);
                Emit(CitadelMark.Rock, edge, ray * (radius * 1.1f) + Vector2.up * 1.55f,
                    Range(-45f, 45f), Range(.25f, .45f), .4f, spin: Range(-260f, 260f), gravity: 9f, endScale: .65f);
            }
        }

        private void Sparks(Vector2 position, Vector2 direction, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i - (count - 1) * .5f) * 35f + Range(-15f, 15f);
                Vector2 ray = ShotPattern.Rotate(direction, angle);
                Emit(CitadelMark.Spark, position + ray * .05f, ray * Range(2.45f, 4.1f), Angle(ray),
                    Range(.28f, .48f), Range(.135f, .21f), gravity: 1.5f);
            }
        }

        private void Emit(CitadelMark kind, Vector2 position, Vector2 velocity, float rotation, float size,
            float lifetime, float spin = 0f, float gravity = 0f, float endScale = .24f, float opacity = 1f)
        {
            if (!game || !game.Running)
            {
                return;
            }

            ref var mote = ref motes[nextMote];
            nextMote = (nextMote + 1) % motes.Length;
            if (!mote.Renderer.enabled)
            {
                ActiveCount++;
            }
            mote.Position = position;
            mote.Velocity = velocity;
            mote.Rotation = rotation;
            mote.Spin = spin;
            mote.Gravity = gravity;
            mote.Size = size;
            mote.EndScale = endScale;
            mote.Opacity = opacity;
            mote.Age = 0f;
            mote.Lifetime = lifetime;
            var renderer = mote.Renderer;
            renderer.sprite = marks[(int)kind];
            renderer.sortingOrder = kind == CitadelMark.Dust ? -1 : 12;
            renderer.enabled = true;
            Draw(ref mote, 0f);
        }

        private void LateUpdate()
        {
            if (!game || !game.Running || ActiveCount == 0 || Time.deltaTime <= 0f)
            {
                return;
            }
            float dt = Time.deltaTime;
            for (int i = 0; i < motes.Length; i++)
            {
                ref var mote = ref motes[i];
                if (!mote.Renderer.enabled)
                {
                    continue;
                }
                mote.Age += dt;
                if (mote.Age >= mote.Lifetime)
                {
                    mote.Renderer.enabled = false;
                    ActiveCount--;
                    continue;
                }
                mote.Velocity.y -= mote.Gravity * dt;
                mote.Position += mote.Velocity * dt;
                mote.Rotation += mote.Spin * dt;
                Draw(ref mote, mote.Age / mote.Lifetime);
            }
        }

        private static void Draw(ref CitadelFeedbackMote mote, float progress)
        {
            var item = mote.Renderer.transform;
            item.SetPositionAndRotation(mote.Position, Quaternion.Euler(0f, 0f, mote.Rotation));
            item.localScale = Vector3.one * (mote.Size * Mathf.Lerp(1f, mote.EndScale, progress));
            float alpha = mote.Opacity * (1f - Mathf.InverseLerp(.32f, 1f, progress));
            mote.Renderer.color = new Color(1f, 1f, 1f, alpha);
        }

        private float Range(float min, float max)
        {
            return Mathf.Lerp(min, max, (float)variation.NextDouble());
        }

        private static Vector2 Unit(Vector2 direction)
        {
            return direction.sqrMagnitude > .0001f ? direction.normalized : Vector2.right;
        }

        private static float Angle(Vector2 direction)
        {
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }

        private void OnDestroy()
        {
            foreach (var mark in marks)
            {
                if (mark)
                {
                    Destroy(mark);
                }
            }
        }
    }
}
