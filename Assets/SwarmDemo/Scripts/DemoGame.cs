using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SwarmDemo
{
    public sealed class DemoGame : MonoBehaviour
    {
        public WeaponDefinition weaponDefinition;
        public Sprite square;
        public Sprite disc;
        public Sprite ring;
        public Sprite diamond;
        public Camera arenaCamera;
        public float runDuration = 180;
        public readonly List<EnemyAgent> Enemies = new List<EnemyAgent>();
        public readonly List<UpgradeKind> Choices = new List<UpgradeKind>();
        public WeaponState Weapon { get; private set; }
        public PlayerController Player { get; private set; }
        public ProjectilePool Projectiles { get; private set; }
        public ProjectileSpawner ProjectileSpawner { get; private set; }
        public RunPhase Phase { get; private set; } = RunPhase.Ready;

        public bool Running
        {
            get
            {
                return Phase == RunPhase.Playing;
            }
        }

        public float Elapsed { get; private set; }
        public int Kills { get; private set; }
        public int Level { get; private set; } = 1;
        public int Experience { get; private set; }

        public int NextLevel
        {
            get
            {
                return 8 + (Level - 1) * 5;
            }
        }

        public bool Muted { get; private set; }

        float spawnTimer;
        int nextEnemyId;
        AudioSource audioSource;
        readonly Dictionary<int, AudioClip> clips = new Dictionary<int, AudioClip>();
        Transform actors;
        void Awake()
        {
            Time.timeScale = 1;
            Weapon = new WeaponState(weaponDefinition);
            actors = new GameObject("Runtime actors").transform;
            actors.SetParent(transform);
            var projectileRoot = new GameObject("Projectile pool").transform;
            projectileRoot.SetParent(transform);
            Projectiles = new ProjectilePool(projectileRoot);
            ProjectileSpawner = new ProjectileSpawner(this, Projectiles);
            var pilot = new GameObject("Player");
            pilot.transform.SetParent(actors);
            Player = pilot.AddComponent<PlayerController>();
            Player.Initialize(this);
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            gameObject.AddComponent<DemoHud>().Initialize(this);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.mKey.wasPressedThisFrame)
                {
                    Muted = !Muted;
                }

                if (Phase == RunPhase.Ready && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                {
                    StartRun();
                }
                else if ((Phase == RunPhase.Won || Phase == RunPhase.Lost) && keyboard.rKey.wasPressedThisFrame)
                {
                    Restart();
                }
                else if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    TogglePause();
                }

                if (Phase == RunPhase.Upgrade)
                {
                    if (keyboard.digit1Key.wasPressedThisFrame)
                    {
                        Choose(0);
                    }
                    else if (keyboard.digit2Key.wasPressedThisFrame)
                    {
                        Choose(1);
                    }
                    else if (keyboard.digit3Key.wasPressedThisFrame)
                    {
                        Choose(2);
                    }
                }

                if (Running && keyboard.f1Key.wasPressedThisFrame)
                {
                    GrantDemoCombo();
                }
            }

            if (!Running)
            {
                return;
            }

            Elapsed += Time.deltaTime;
            if (Elapsed >= runDuration)
            {
                End(true);
                return;
            }

            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0)
            {
                spawnTimer = Mathf.Max(.18f, .85f - Elapsed * .0035f);
                int count = 1 + Mathf.FloorToInt(Elapsed / 55);
                for (int i = 0; i < count && Enemies.Count < 130; i++)
                {
                    SpawnEnemy();
                }
            }
        }

        void LateUpdate()
        {
            if (!Player || !arenaCamera)
            {
                return;
            }

            Vector3 p = Player.transform.position;
            arenaCamera.transform.position = Vector3.Lerp(arenaCamera.transform.position, new Vector3(p.x, p.y, -10), 1 - Mathf.Exp(-8 * Time.unscaledDeltaTime));
        }

        public void StartRun()
        {
            if (Phase != RunPhase.Ready)
            {
                return;
            }

            Phase = RunPhase.Playing;
            for (int i = 0; i < 7; i++)
            {
                SpawnEnemy();
            }
        }

        public void TogglePause()
        {
            if (Phase == RunPhase.Playing)
            {
                Phase = RunPhase.Paused;
                Time.timeScale = 0;
            }
            else if (Phase == RunPhase.Paused)
            {
                Phase = RunPhase.Playing;
                Time.timeScale = 1;
            }
        }

        public void End(bool won)
        {
            Phase = won ? RunPhase.Won : RunPhase.Lost;
            Time.timeScale = 0;
        }

        public void Restart()
        {
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
        }

        public EnemyAgent SpawnEnemy(Vector2? at = null, int forceKind = -1)
        {
            Vector2 p = at ?? Player.Position + Random.insideUnitCircle.normalized * Random.Range(12f, 17f);
            p.x = Mathf.Clamp(p.x, -29, 29);
            p.y = Mathf.Clamp(p.y, -29, 29);
            var go = new GameObject("Enemy " + nextEnemyId);
            go.transform.SetParent(actors);
            go.transform.position = p;
            int kind = forceKind >= 0 ? forceKind : Elapsed > 45 && Random.value < .18f ? 2 : Elapsed > 20 && Random.value < .3f ? 1 : 0;
            var enemy = go.AddComponent<EnemyAgent>();
            enemy.Initialize(this, nextEnemyId++, kind, 1 + Elapsed / 240);
            Enemies.Add(enemy);
            return enemy;
        }

        public EnemyAgent FindTarget(Vector2 origin, float range)
        {
            EnemyAgent best = null;
            float distance = range * range;
            foreach (var enemy in Enemies)
            {
                if (!enemy || !enemy.Alive)
                {
                    continue;
                }

                float candidate = (enemy.Position - origin).sqrMagnitude;
                if (candidate < distance)
                {
                    distance = candidate;
                    best = enemy;
                }
            }

            return best;
        }

        public void Killed(EnemyAgent enemy, int experience)
        {
            Kills++;
            Enemies.Remove(enemy);
            var orb = new GameObject("Experience");
            orb.transform.SetParent(actors);
            orb.transform.position = enemy.Position;
            orb.AddComponent<ExperienceOrb>().Initialize(this, experience);
        }

        public void GainExperience(int amount)
        {
            Experience += amount;
            if (Running && Experience >= NextLevel)
            {
                OfferUpgrades();
            }
        }

        void OfferUpgrades()
        {
            Experience -= NextLevel;
            Level++;
            Phase = RunPhase.Upgrade;
            Time.timeScale = 0;
            Choices.Clear();
            var candidates = new List<UpgradeKind>();
            foreach (UpgradeKind kind in System.Enum.GetValues(typeof(UpgradeKind)))
            {
                if (CanOffer(kind))
                {
                    candidates.Add(kind);
                }
            }

            while (Choices.Count < 3 && candidates.Count > 0)
            {
                int index = Random.Range(0, candidates.Count);
                Choices.Add(candidates[index]);
                candidates.RemoveAt(index);
            }

            Sound(1000, .16f, .08f);
        }

        public int Rank(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Multishot:
                    return Weapon.Multishot;
                case UpgradeKind.Pierce:
                    return Weapon.Pierce;
                case UpgradeKind.Split:
                    return Weapon.Split;
                case UpgradeKind.Power:
                    return Weapon.Power;
                case UpgradeKind.Haste:
                    return Weapon.Haste;
                case UpgradeKind.Mobility:
                    return Weapon.Mobility;
                case UpgradeKind.FollowUpCount:
                    return Weapon.FollowUpCount;
                case UpgradeKind.FollowUpPower:
                    return Weapon.FollowUpPower;
                default:
                    return 0;
            }
        }

        public int MaxRank(UpgradeKind kind)
        {
            return kind == UpgradeKind.Repair ? int.MaxValue : kind == UpgradeKind.Power || kind == UpgradeKind.FollowUpPower ? 8 : kind == UpgradeKind.FollowUpCount ? 5 : 3;
        }

        public bool CanOffer(UpgradeKind kind)
        {
            return Rank(kind) < MaxRank(kind) && (kind != UpgradeKind.FollowUpPower || Weapon.FollowUpCount > 0);
        }

        public void Choose(int index)
        {
            if (Phase != RunPhase.Upgrade || index < 0 || index >= Choices.Count)
            {
                return;
            }

            Apply(Choices[index]);
            Choices.Clear();
            Phase = RunPhase.Playing;
            Time.timeScale = 1;
            if (Experience >= NextLevel)
            {
                OfferUpgrades();
            }
        }

        public void Apply(UpgradeKind kind)
        {
            if (Rank(kind) >= MaxRank(kind))
            {
                return;
            }

            switch (kind)
            {
                case UpgradeKind.Multishot:
                    Weapon.Multishot++;
                    break;
                case UpgradeKind.Pierce:
                    Weapon.Pierce++;
                    break;
                case UpgradeKind.Split:
                    Weapon.Split++;
                    break;
                case UpgradeKind.Power:
                    Weapon.Power++;
                    Weapon.Damage = weaponDefinition.damage * (1 + Weapon.Power * .25f);
                    break;
                case UpgradeKind.Haste:
                    Weapon.Haste++;
                    Weapon.Interval = weaponDefinition.fireInterval / (1 + Weapon.Haste * .2f);
                    break;
                case UpgradeKind.Mobility:
                    Weapon.Mobility++;
                    break;
                case UpgradeKind.FollowUpCount:
                    Weapon.FollowUpCount++;
                    break;
                case UpgradeKind.FollowUpPower:
                    Weapon.FollowUpPower++;
                    break;
                case UpgradeKind.Repair:
                    Player.Heal(30);
                    break;
            }

            Pulse(Player.Position, DemoVisuals.Cyan, 2);
        }

        public bool DemoComboUsed { get; private set; }

        public void GrantDemoCombo()
        {
            if (DemoComboUsed)
            {
                return;
            }

            DemoComboUsed = true;
            Apply(UpgradeKind.Multishot);
            Apply(UpgradeKind.Pierce);
            Apply(UpgradeKind.Pierce);
            Apply(UpgradeKind.Split);
        }

        public void Pulse(Vector2 position, Color color, float scale)
        {
            var renderer = DemoVisuals.Sprite("Impact", actors, ring, position, Vector2.one, color, 9);
            renderer.gameObject.AddComponent<ImpactPulse>().Initialize(renderer, color, scale);
        }

        public void Sound(int frequency, float duration, float volume)
        {
            if (Muted || !audioSource)
            {
                return;
            }

            if (!clips.TryGetValue(frequency, out var clip))
            {
                int count = Mathf.CeilToInt(22050 * duration);
                var samples = new float[count];
                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / count;
                    samples[i] = Mathf.Sin(2 * Mathf.PI * frequency * i / 22050f * (1 - .2f * t)) * (1 - t) * (1 - t);
                }

                clip = AudioClip.Create("Tone " + frequency, count, 1, 22050, false);
                clip.SetData(samples, 0);
                clips.Add(frequency, clip);
            }

            audioSource.PlayOneShot(clip, volume);
        }

        void OnDestroy()
        {
            Time.timeScale = 1;
            foreach (var clip in clips.Values)
            {
                if (clip)
                {
                    Destroy(clip);
                }
            }
        }
    }
}
