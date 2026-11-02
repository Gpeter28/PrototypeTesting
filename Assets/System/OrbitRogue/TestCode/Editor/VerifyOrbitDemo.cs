using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Peter28.System.OrbitRogue
{
    [InitializeOnLoad]
    public static class VerifyOrbitDemo
    {
        private const string Pending = "OrbitRogue.VerificationPending";
        private static double nextStep;
        private static int step;
        private static Vector3 startPosition;
        private static float startYaw;
        private static Vector3 expectedForward;

        static VerifyOrbitDemo()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene(OrbitDemoBuilder.ScenePath);
            SessionState.SetBool(Pending, true);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
            {
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                Application.runInBackground = true;
                if (Mouse.current == null)
                {
                    InputSystem.AddDevice<Mouse>();
                }
                if (Keyboard.current == null)
                {
                    InputSystem.AddDevice<Keyboard>();
                }
                step = 0;
                nextStep = EditorApplication.timeSinceStartup + 3.5;
                EditorApplication.update += Tick;
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new global::System.InvalidOperationException(message);
            }
            Debug.Log("ORBIT_CHECK_OK " + message);
        }

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup < nextStep)
            {
                return;
            }
            try
            {
                OrbitGame game = Object.FindAnyObjectByType<OrbitGame>();
                Require(game != null, "Game exists");
                if (step == 0)
                {
                    Require(game.Wave == 1 && game.Enemies.Count == 5, "First wave spawned");
                    Require(game.Player.Health == 100, "Player initial health");
                    Capture(game.CameraRig.GetComponent<Camera>());
                    startYaw = game.CameraRig.Yaw;
                    Mouse mouse = Mouse.current;
                    Require(mouse != null && Keyboard.current != null, "Input devices available");
                    MouseState orbitInput = new MouseState
                    {
                        delta = new Vector2(200f, 0f)
                    };
                    InputSystem.QueueStateEvent(mouse, orbitInput.WithButton(MouseButton.Right));
                    nextStep = EditorApplication.timeSinceStartup + 0.25;
                }
                else if (step == 1)
                {
                    Require(Mathf.Abs(game.CameraRig.Yaw - startYaw) > 10f, "Right mouse rotates camera");
                    InputSystem.QueueStateEvent(Mouse.current, new MouseState());
                    startPosition = game.Player.transform.position;
                    expectedForward = game.CameraRig.Forward;
                    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
                    nextStep = EditorApplication.timeSinceStartup + 0.4;
                }
                else if (step == 2)
                {
                    Vector3 movement = game.Player.transform.position - startPosition;
                    Require(movement.magnitude > 0.5f && Vector3.Dot(movement.normalized, expectedForward) > 0.95f, "W movement follows rotated camera");
                    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W, Key.Space));
                    nextStep = EditorApplication.timeSinceStartup + 0.08;
                }
                else if (step == 3)
                {
                    Require(game.Player.DashRemaining > 0.5f, "Space triggers dash cooldown");
                    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
                    nextStep = EditorApplication.timeSinceStartup + 0.4;
                }
                else if (step == 4)
                {
                    OrbitEnemy enemy = game.Enemies[0];
                    CharacterController controller = enemy.GetComponent<CharacterController>();
                    controller.enabled = false;
                    enemy.transform.position = game.Player.transform.position + Vector3.forward * 1.5f;
                    controller.enabled = true;
                    int health = enemy.Health;
                    game.Attack(game.Player.transform.position, Vector3.forward, 10);
                    Require(enemy.Health == health - 10, "Slash damages enemy in front");
                    int count = game.Enemies.Count;
                    enemy.Hit(1000, Vector3.forward);
                    Require(game.Enemies.Count == count - 1, "Enemy death unregisters");
                    game.Player.Hit(12);
                    Require(game.Player.Health == 88, "Player takes damage after dash immunity");
                    game.Player.Upgrade(2);
                    Require(game.Player.Health == 130 && game.Player.MaxHealth == 130, "Vitality upgrade heals and raises cap");
                    game.Player.Upgrade(0);
                    Require(game.Player.Damage == 37, "Damage upgrade");
                    for (int i = game.Enemies.Count - 1; i >= 0; i--)
                    {
                        game.Enemies[i].Hit(1000, Vector3.forward);
                    }
                    nextStep = EditorApplication.timeSinceStartup + 0.5;
                }
                else if (step == 5)
                {
                    Require(!game.IsRunning, "Clearing wave opens upgrade choice");
                    game.Choose(1);
                    Require(game.Wave == 2 && game.Enemies.Count == 7 && game.IsRunning, "Choosing blessing starts second wave");
                    for (int i = game.Enemies.Count - 1; i >= 0; i--)
                    {
                        game.Enemies[i].Hit(1000, Vector3.forward);
                    }
                    nextStep = EditorApplication.timeSinceStartup + 1.2;
                }
                else if (step == 6)
                {
                    game.Choose(0);
                    Require(game.Wave == 3 && game.Enemies.Count == 9 && game.Enemies[0].Elite, "Final wave includes elite");
                    for (int i = game.Enemies.Count - 1; i >= 0; i--)
                    {
                        game.Enemies[i].Hit(1000, Vector3.forward);
                    }
                    nextStep = EditorApplication.timeSinceStartup + 1.2;
                }
                else
                {
                    Require(!game.IsRunning, "Final wave ends expedition");
                    Debug.Log("ORBIT_ROGUE_VERIFICATION_OK");
                    Complete(0);
                }
                step++;
            }
            catch (global::System.Exception exception)
            {
                Debug.LogException(exception);
                Complete(1);
            }
        }

        private static void Capture(Camera camera)
        {
            RenderTexture render = new RenderTexture(1440, 900, 24);
            RenderTexture previous = RenderTexture.active;
            camera.targetTexture = render;
            camera.Render();
            RenderTexture.active = render;
            Texture2D image = new Texture2D(1440, 900, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1440, 900), 0, 0);
            image.Apply();
            global::System.IO.File.WriteAllBytes(OrbitDemoBuilder.Root + "/Preview.png", image.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = previous;
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(render);
        }

        private static void Complete(int exitCode)
        {
            SessionState.SetBool(Pending, false);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(exitCode);
        }
    }
}
