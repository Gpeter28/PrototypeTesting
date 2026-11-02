using UnityEngine;

namespace Peter28.System.FPSSystem
{
    [DefaultExecutionOrder(100)]
    public sealed class FpsWeapon : MonoBehaviour
    {
        public FpsMotor Motor;
        public FpsAudio Audio;
        public Transform Model;
        public Transform Muzzle;
        public GameObject MuzzleFlash;
        public Material TracerMaterial;
        public int MagazineSize = 30;
        public float Damage = 28f;
        public float FireInterval = 0.095f;
        public float ReloadDuration = 1.35f;
        public float Range = 100f;
        private float nextShot;
        private float reloadEnds;
        private float flashEnds;
        private float kick;
        private readonly FpsInputBuffer reloadBuffer = new FpsInputBuffer();

        public int Ammo { get; private set; }
        public bool Reloading { get; private set; }
        public float HitMarkerUntil { get; private set; }
        public int ShotsFired { get; private set; }
        public int ConfirmedHits { get; private set; }

        private void Awake()
        {
            ResetWeapon();
        }

        private void Update()
        {
            if (!Motor.InputEnabled || Time.timeScale == 0f)
            {
                return;
            }
            FpsInputFrame frame = Motor.CurrentInput;
            if (frame.ReloadPressed)
            {
                reloadBuffer.Push(Time.time, 0.2f);
            }
            TickReload();
            if (!Reloading && Ammo < MagazineSize && reloadBuffer.Consume(Time.time))
            {
                BeginReload();
            }
            if (frame.Fire && !Reloading)
            {
                if (Ammo > 0)
                {
                    TryFire();
                }
                else
                {
                    BeginReload();
                }
            }
            if (MuzzleFlash != null)
            {
                MuzzleFlash.SetActive(Time.time < flashEnds);
            }
            kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 0.7f);
            if (Model != null)
            {
                Vector3 target = frame.Aim ? new Vector3(0f, -0.17f, 0.42f) : new Vector3(0.29f, -0.29f, 0.5f);
                target += new Vector3(-frame.Look.x * 0.0007f, -frame.Look.y * 0.0007f, -kick);
                Model.localPosition = Vector3.Lerp(Model.localPosition, target, 1f - Mathf.Exp(-18f * Time.deltaTime));
                float tilt = Reloading ? -28f * Mathf.Sin(Mathf.Clamp01((reloadEnds - Time.time) / ReloadDuration) * Mathf.PI) : 0f;
                Model.localRotation = Quaternion.Euler(tilt, 0f, Motor.Sliding ? -12f : 0f);
            }
        }

        public bool TryFire()
        {
            if (!Motor.InputEnabled || Reloading || Ammo <= 0 || Time.time < nextShot)
            {
                return false;
            }
            nextShot = Time.time + FireInterval;
            Ammo--;
            ShotsFired++;
            kick = 0.045f;
            flashEnds = Time.time + 0.04f;
            Motor.AddRecoil(Motor.Aiming ? 0.5f : 1f);
            if (Audio != null)
            {
                Audio.PlayShot();
            }
            Camera camera = Motor.View;
            Ray ray = new Ray(camera.transform.position, camera.transform.forward);
            Vector3 end = ray.GetPoint(Range);
            if (Physics.Raycast(ray, out RaycastHit hit, Range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                FpsEnemy enemy = hit.collider.GetComponentInParent<FpsEnemy>();
                if (enemy != null && !enemy.Health.IsDead)
                {
                    bool headshot = hit.point.y - enemy.transform.position.y > 1.45f;
                    enemy.Health.Damage(Damage * (headshot ? 1.8f : 1f));
                    HitMarkerUntil = Time.time + 0.12f;
                    ConfirmedHits++;
                    if (Audio != null)
                    {
                        Audio.PlayHit();
                    }
                }
            }
            FpsEffects.Tracer(Muzzle != null ? Muzzle.position : ray.origin, end, new Color(1f, 0.8f, 0.35f), TracerMaterial);
            return true;
        }

        public bool BeginReload()
        {
            if (Reloading || Ammo == MagazineSize)
            {
                return false;
            }
            Reloading = true;
            reloadEnds = Time.time + ReloadDuration;
            if (Audio != null)
            {
                Audio.PlayReload();
            }
            return true;
        }

        private void TickReload()
        {
            if (Reloading && Time.time >= reloadEnds)
            {
                Reloading = false;
                Ammo = MagazineSize;
            }
        }

        public void ResetWeapon()
        {
            Ammo = MagazineSize;
            Reloading = false;
            nextShot = 0f;
            flashEnds = 0f;
            HitMarkerUntil = 0f;
            kick = 0f;
            reloadBuffer.Clear();
            if (MuzzleFlash != null)
            {
                MuzzleFlash.SetActive(false);
            }
        }
    }
}
