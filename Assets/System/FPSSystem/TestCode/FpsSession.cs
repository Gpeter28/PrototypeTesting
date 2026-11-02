using UnityEngine;
using UnityEngine.InputSystem;

namespace Peter28.System.FPSSystem
{
    public sealed class FpsSession : MonoBehaviour
    {
        public FpsMotor Player;
        public FpsWeapon Weapon;
        public FpsEnemy EnemyPrefab;
        public Transform[] SpawnPoints;
        public int TotalWaves = 3;
        private FpsHealth playerHealth;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private float nextWaveAt;
        private bool waveQueued;

        public bool Started { get; private set; }
        public bool Paused { get; private set; }
        public bool Finished { get; private set; }
        public bool Victory { get; private set; }
        public int Wave { get; private set; }
        public int EnemiesRemaining { get; private set; }
        public int Kills { get; private set; }
        public float Elapsed { get; private set; }
        public FpsHealth PlayerHealth { get; private set; }

        private void Awake()
        {
            Time.timeScale = 1f;
            playerHealth = Player.GetComponent<FpsHealth>();
            PlayerHealth = playerHealth;
            startPosition = Player.transform.position;
            startRotation = Player.transform.rotation;
            SetControl(false);
        }

        private void OnEnable()
        {
            playerHealth = Player.GetComponent<FpsHealth>();
            PlayerHealth = playerHealth;
            playerHealth.Died += OnPlayerDeath;
        }

        private void Start()
        {
            if (global::System.Array.IndexOf(global::System.Environment.GetCommandLineArgs(), "-fps-verify") >= 0)
            {
                FpsPlayVerification verification = new GameObject("Standalone FPS verification").AddComponent<FpsPlayVerification>();
                verification.ReportPath = "Logs/FPSPlayerVerification.txt";
                verification.QuitWhenFinished = true;
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.Died -= OnPlayerDeath;
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard != null && keyboard.f5Key.wasPressedThisFrame)
            {
                Restart();
                return;
            }
            bool confirm = keyboard != null && keyboard.enterKey.wasPressedThisFrame;
            if (!Started || Finished)
            {
                if (confirm || (mouse != null && mouse.leftButton.wasPressedThisFrame))
                {
                    Restart();
                }
                return;
            }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                SetPaused(!Paused);
            }
            if (Paused && confirm)
            {
                SetPaused(false);
            }
            if (Paused)
            {
                return;
            }
            Elapsed += Time.deltaTime;
            if (Player.transform.position.y < -10f)
            {
                playerHealth.Damage(playerHealth.MaxHealth);
            }
            if (waveQueued && Time.time >= nextWaveAt)
            {
                SpawnWave();
            }
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            foreach (FpsEnemy enemy in FindObjectsByType<FpsEnemy>())
            {
                enemy.gameObject.SetActive(false);
                Destroy(enemy.gameObject);
            }
            foreach (FpsProjectile projectile in FindObjectsByType<FpsProjectile>())
            {
                projectile.gameObject.SetActive(false);
                Destroy(projectile.gameObject);
            }
            Player.ResetAt(startPosition, startRotation);
            playerHealth.ResetHealth();
            Weapon.ResetWeapon();
            Started = true;
            Paused = false;
            Finished = false;
            Victory = false;
            Kills = 0;
            Wave = 0;
            EnemiesRemaining = 0;
            Elapsed = 0f;
            waveQueued = false;
            SetControl(true);
            SpawnWave();
        }

        private void SpawnWave()
        {
            waveQueued = false;
            Wave++;
            int count = 3 + Wave * 2;
            EnemiesRemaining = count;
            Weapon.ResetWeapon();
            for (int i = 0; i < count; i++)
            {
                Transform spawn = SpawnPoints[i % SpawnPoints.Length];
                Vector3 position = spawn.position + spawn.right * (i / SpawnPoints.Length) * 1.5f;
                FpsEnemy enemy = Instantiate(EnemyPrefab, position, spawn.rotation);
                enemy.name = "Sentinel " + Wave + "-" + (i + 1);
                enemy.Target = Player;
                enemy.ShotInterval = Mathf.Max(0.7f, 1.6f - Wave * 0.2f);
                enemy.Health.Died += OnEnemyDeath;
            }
        }

        private void OnEnemyDeath()
        {
            if (Finished)
            {
                return;
            }
            Kills++;
            EnemiesRemaining--;
            if (EnemiesRemaining > 0)
            {
                return;
            }
            if (Wave >= TotalWaves)
            {
                Victory = true;
                Finish();
            }
            else
            {
                waveQueued = true;
                nextWaveAt = Time.time + 3f;
                playerHealth.ResetHealth();
            }
        }

        private void OnPlayerDeath()
        {
            if (Finished)
            {
                return;
            }
            Victory = false;
            Finish();
        }

        private void Finish()
        {
            Finished = true;
            SetControl(false);
        }

        public void SetPaused(bool paused)
        {
            if (!Started || Finished)
            {
                return;
            }
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            SetControl(!paused);
        }

        private void SetControl(bool enabled)
        {
            Player.InputEnabled = enabled;
            Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !enabled;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && Started && !Finished && !Paused)
            {
                SetPaused(true);
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
