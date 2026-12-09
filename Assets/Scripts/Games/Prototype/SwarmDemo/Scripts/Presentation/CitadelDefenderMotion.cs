using System;
using System.Collections.Generic;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class CitadelDefenderMotion
    {
        private const int DashPose = 9;
        private const int FlinchPose = 10;
        private const int StrikePose = 11;
        private const int BracePose = 12;
        private static readonly Dictionary<string, Sprite[]> Sheets = new Dictionary<string, Sprite[]>();

        private readonly SpriteRenderer body;
        private readonly SpriteRenderer weapon;
        private readonly Sprite[] poses;
        private readonly Sprite[] bow;
        private readonly Vector3 restPosition;
        private readonly Quaternion restRotation;
        private readonly CitadelDefender defender;
        private readonly float strikeDuration;
        private float gait;
        private float hurtRemaining;
        private float strikeRemaining;
        private float anticipation;
        private Vector2 aim;
        private int facing = 1;

        public CitadelDefenderMotion(SpriteRenderer actor, Transform weaponPivot, CitadelDefender role)
        {
            body = actor;
            defender = role;
            poses = LoadSheet(role.ToString());
            strikeDuration = role == CitadelDefender.HouseholdMarshal ? .34f : .22f;
            foreach (var part in weaponPivot.GetComponentsInChildren<SpriteRenderer>())
            {
                if (part.enabled && part.sprite && part.transform != weaponPivot)
                {
                    weapon = part;
                    break;
                }
            }
            if (weapon)
            {
                restPosition = weapon.transform.localPosition;
                restRotation = weapon.transform.localRotation;
                if (role == CitadelDefender.HouseholdBowman)
                {
                    bow = LoadSheet("Longbow");
                }
            }
        }

        public void Aim(Vector2 direction, float cooldown, float interval)
        {
            aim = direction;
            float drawWindow = Mathf.Clamp(interval * .5f, .07f, .32f);
            anticipation = Mathf.Clamp01(1f - cooldown / drawWindow);
        }

        public void Strike()
        {
            strikeRemaining = strikeDuration;
            anticipation = 0f;
        }

        public void Flinch()
        {
            hurtRemaining = .16f;
        }

        public void Draw(Vector2 step, bool dashing, float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            float distance = step.magnitude;
            Vector2 heading = dashing || aim == Vector2.zero ? step.normalized : aim;
            if (Mathf.Abs(heading.x) > .15f)
            {
                facing = heading.x < 0f ? -1 : 1;
            }
            body.flipX = facing < 0;
            gait = Mathf.Repeat(gait + distance * .44f, 1f);
            float release = Mathf.Clamp01(strikeRemaining / strikeDuration);
            int frame = distance > .0001f ? 1 + Mathf.FloorToInt(gait * 8f) : 0;
            if (dashing)
            {
                frame = DashPose;
            }
            else if (hurtRemaining > 0f)
            {
                frame = FlinchPose;
            }
            else if (release > .45f)
            {
                frame = StrikePose;
            }
            else if (anticipation > .62f && distance < .001f)
            {
                frame = BracePose;
            }
            if (poses.Length > frame)
            {
                body.sprite = poses[frame];
            }
            if (weapon)
            {
                DrawWeapon(distance, dashing, release);
            }

            strikeRemaining = Mathf.Max(0f, strikeRemaining - deltaTime);
            hurtRemaining = Mathf.Max(0f, hurtRemaining - deltaTime);
            anticipation = 0f;
            aim = Vector2.zero;
        }

        private void DrawWeapon(float distance, bool dashing, float release)
        {
            float step = distance > .0001f ? Mathf.Sin(gait * 2f * Mathf.PI) : 0f;
            float angle = step * 4f;
            float reach = 0f;
            if (defender == CitadelDefender.HouseholdGuard || defender == CitadelDefender.HouseholdMarshal)
            {
                float sweep = defender == CitadelDefender.HouseholdMarshal ? 90f : 65f;
                angle += anticipation * sweep;
                angle -= Mathf.Sin((1f - release) * Mathf.PI) * release * sweep * 2f;
                reach = .2f * release - .07f * anticipation;
            }
            else
            {
                float recoil = release * release;
                reach = -.21f * recoil - .045f * anticipation;
                angle += 12f * recoil;
                if (bow != null && bow.Length == 5)
                {
                    int nock = release > .52f ? 4 : Mathf.RoundToInt(3f * anticipation);
                    weapon.sprite = bow[nock];
                }
            }
            if (dashing)
            {
                angle += 27f;
                reach -= .14f;
            }
            angle += hurtRemaining / .16f * 15f;
            Quaternion swing = Quaternion.Euler(0f, 0f, angle * facing);
            weapon.transform.localRotation = swing * restRotation;
            weapon.transform.localPosition = swing * (restPosition + new Vector3(reach, step * .025f * facing, 0f));
        }

        private static Sprite[] LoadSheet(string name)
        {
            if (!Sheets.TryGetValue(name, out Sprite[] sprites) || (sprites.Length > 0 && !sprites[0]))
            {
                sprites = Resources.LoadAll<Sprite>("CitadelDefenderMotions/" + name);
                Array.Sort(sprites, CompareNames);
                Sheets[name] = sprites;
            }
            return sprites;
        }

        private static int CompareNames(Sprite first, Sprite second)
        {
            return string.CompareOrdinal(first.name, second.name);
        }
    }
}
