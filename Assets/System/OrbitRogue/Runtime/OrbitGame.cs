using global::System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Peter28.System.OrbitRogue
{
    public sealed class OrbitGame : MonoBehaviour
    {
        public OrbitPlayer Player;
        public OrbitCamera CameraRig;
        public OrbitHud Hud;
        public Sprite EnemySprite;
        public Material SpriteMaterial;
        public Material EffectMaterial;
        public readonly List<OrbitEnemy> Enemies = new List<OrbitEnemy>();
        public bool IsRunning { get; private set; }
        public int Wave { get; private set; }
        private float spawnAt;
        private bool choosing;
        private bool finished;

        private void Start()
        {
            IsRunning = true;
            spawnAt = Time.time + 2f;
            Hud.Message("THE TURNING RUINS", "Survive three waves. Your perspective is your choice.");
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.rKey.wasPressedThisFrame)
                {
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                    return;
                }
                if (choosing)
                {
                    if (keys.digit1Key.wasPressedThisFrame)
                    {
                        Choose(0);
                    }
                    else if (keys.digit2Key.wasPressedThisFrame)
                    {
                        Choose(1);
                    }
                    else if (keys.digit3Key.wasPressedThisFrame)
                    {
                        Choose(2);
                    }
                }
            }
            if (!IsRunning || Time.time < spawnAt || Enemies.Count > 0)
            {
                return;
            }
            if (Wave == 0)
            {
                SpawnWave();
            }
            else if (Wave >= 3)
            {
                Finish(true);
            }
            else
            {
                IsRunning = false;
                choosing = true;
                Hud.ShowChoices(true);
                Hud.Message("WAVE CLEARED", "Choose a blessing. All choices restore your health.");
            }
        }

        public void Choose(int choice)
        {
            if (!choosing)
            {
                return;
            }
            Player.Upgrade(choice);
            choosing = false;
            Hud.ShowChoices(false);
            IsRunning = true;
            SpawnWave();
        }

        private void SpawnWave()
        {
            Wave++;
            int count = 3 + Wave * 2;
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count + Wave * 0.5f;
                Vector3 position = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 10f;
                GameObject actor = new GameObject("Ruin guardian");
                actor.transform.position = position;
                CharacterController controller = actor.AddComponent<CharacterController>();
                controller.height = 1.5f;
                controller.center = Vector3.up * 0.75f;
                controller.radius = 0.36f;
                OrbitEnemy enemy = actor.AddComponent<OrbitEnemy>();
                enemy.Game = this;
                enemy.Elite = Wave == 3 && i == 0;
                enemy.Health = enemy.Elite ? 240 : 35 + Wave * 15;
                GameObject visual = new GameObject("Pixel billboard");
                visual.transform.SetParent(actor.transform, false);
                SpriteRenderer sprite = visual.AddComponent<SpriteRenderer>();
                sprite.sprite = EnemySprite;
                sprite.sharedMaterial = SpriteMaterial;
                visual.transform.localScale = Vector3.one * (enemy.Elite ? 1.7f : 1f);
                OrbitActorView view = actor.AddComponent<OrbitActorView>();
                view.Visual = visual.transform;
                view.Sprite = sprite;
                view.CameraRig = CameraRig;
                enemy.View = view;
                Enemies.Add(enemy);
                Effect(position, 1f, new Color(0.7f, 0.3f, 1f));
            }
            spawnAt = Time.time + 1f;
            Hud.Message("WAVE " + Wave + " / 3", Wave == 3 ? "An ancient sentinel has awakened." : "Watch the orange warning circles. Dash through danger.");
        }

        public void Attack(Vector3 position, Vector3 direction, int damage)
        {
            Vector3 centre = position + direction * 1.3f;
            Effect(centre, 1.35f, new Color(0.35f, 1f, 1f));
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                OrbitEnemy enemy = Enemies[i];
                Vector3 delta = enemy.transform.position - position;
                delta.y = 0f;
                if (delta.magnitude < 3f && Vector3.Dot(delta.normalized, direction) > 0.15f)
                {
                    enemy.Hit(damage, direction);
                }
            }
        }

        public void Effect(Vector3 position, float radius, Color color, float duration = 0.3f)
        {
            GameObject effect = new GameObject("Combat ring");
            LineRenderer line = effect.AddComponent<LineRenderer>();
            line.sharedMaterial = EffectMaterial;
            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = 40;
            line.startColor = color;
            line.endColor = color;
            line.widthMultiplier = 0.1f;
            for (int i = 0; i < 40; i++)
            {
                float angle = i * Mathf.PI * 2f / 40;
                line.SetPosition(i, position + new Vector3(Mathf.Cos(angle) * radius, 0.12f, Mathf.Sin(angle) * radius));
            }
            effect.AddComponent<OrbitEffect>().Duration = duration;
        }

        public void Finish(bool victory)
        {
            if (finished)
            {
                return;
            }
            finished = true;
            IsRunning = false;
            Hud.Message(victory ? "RUINS RECLAIMED" : "THE RUINS REMEMBER", "Press R to start a new expedition.");
        }
    }
}
