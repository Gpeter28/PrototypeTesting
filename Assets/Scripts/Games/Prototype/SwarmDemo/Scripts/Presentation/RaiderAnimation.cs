using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    internal sealed class RaiderAnimation
    {
        private static readonly string[] SheetNames =
        {
            "HornedAxeman", "DuneRunner", "BardedReaver"
        };
        private static readonly Sprite[][] Sheets = new Sprite[3][];
        private readonly SpriteRenderer body;
        private readonly Sprite[] poses;
        private readonly Vector3 restPosition;
        private readonly float strideLength;
        private readonly bool facesLeft;
        private readonly bool hasAxe;
        private Vector2 lastPosition;
        private Vector2 recoilDirection;
        private float gait;
        private float swing;
        private float recoil;

        public RaiderAnimation(SpriteRenderer renderer, int kind, int id, Vector2 position)
        {
            body = renderer;
            lastPosition = position;
            restPosition = body.transform.localPosition;
            facesLeft = kind == 2;
            hasAxe = kind == 0;
            strideLength = kind == 1 ? 1.6f : kind == 2 ? 1.18f : 1.04f;
            gait = id % 6;
            if (Sheets[kind] == null)
            {
                var sprites = Resources.LoadAll<Sprite>("CitadelRaiderMotions/" + SheetNames[kind]);
                global::System.Array.Sort(sprites, CompareFrames);
                Sheets[kind] = sprites;
            }
            poses = Sheets[kind];
        }

        private static int CompareFrames(Sprite left, Sprite right)
        {
            return global::System.StringComparer.Ordinal.Compare(left.name, right.name);
        }

        public void Swing()
        {
            if (swing <= 0)
            {
                swing = .46f;
            }
        }

        public void Recoil(Vector2 direction)
        {
            recoil = .18f;
            recoilDirection = direction.normalized;
        }

        public void Render(Vector2 position, Vector2 look, float targetRangeSquared, CitadelEnemyAttack attack, float delta)
        {
            if (poses.Length != 15)
            {
                return;
            }
            float distance = Vector2.Distance(position, lastPosition);
            lastPosition = position;
            gait = Mathf.Repeat(gait + distance * 6 / strideLength, 6);
            int frame = distance > .0001f ? (int)gait : 14;
            if (hasAxe && targetRangeSquared < 1.6f * 1.6f)
            {
                frame = targetRangeSquared > 1.35f * 1.35f ? 6 : targetRangeSquared > 1.05f * 1.05f ? 7 : 8;
            }
            if (swing > .16f)
            {
                frame = swing > .37f ? 9 : swing > .26f ? 10 : 11;
            }
            if (recoil > 0)
            {
                frame = recoil > .09f ? 12 : 13;
            }
            if (attack != null && attack.PoseFrame >= 0)
            {
                frame = attack.PoseFrame;
                look = attack.AimDirection;
            }
            if (Mathf.Abs(look.x) > .045f)
            {
                body.flipX = facesLeft ? look.x > 0 : look.x < 0;
            }
            body.sprite = poses[frame];
            body.transform.localPosition = restPosition + (Vector3)(recoilDirection * (.12f * recoil / .18f));
            swing = Mathf.Max(0, swing - delta);
            recoil = Mathf.Max(0, recoil - delta);
        }
    }
}
