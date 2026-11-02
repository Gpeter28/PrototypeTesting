using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Peter28.System.FogOfWarSystem
{
    [RequireComponent(typeof(FogWorld))]
    public sealed class FogDemo : MonoBehaviour
    {
        public bool ElevatedTerrain;
        public FogRevealer Player;
        public FogRevealer Beacon;
        public Camera DemoCamera;
        public MeshCollider GroundCollider;
        public UIDocument Hud;

        private FogWorld world;
        private Label stats;
        private Label mode;
        private Image minimap;
        private Texture2D mapTexture;
        private Color32[] mapPixels;
        private Button overviewButton;
        private Button heightButton;
        private Button beaconButton;
        private float hudElapsed;
        private bool uiReady;

        public FogWorld World
        {
            get
            {
                return world;
            }
        }

        private void Awake()
        {
            world = GetComponent<FogWorld>();
            world.UseHeight = ElevatedTerrain;
            // [FOW-1] 建立整张地图的逻辑格子，世界范围 X=[-24,24)、Z=[-20,20)。
            FogGrid grid = new FogGrid(96, 80, 0.5f, new Vector2(-24f, -20f));
            for (int z = 0; z < grid.Depth; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    Vector3 point = grid.CellCenter(x, z);
                    int index = x + z * grid.Width;
                    grid.Ground[index] = FogDemoTerrain.Height(point.x, point.z, ElevatedTerrain);
                    grid.OccluderTop[index] = grid.Ground[index];
                }
            }

            // [FOW-5] 只收集当前演示根对象子层级中带 FogDemoObstacle 的墙/方块。
            // 没有这个组件，或不在子层级中的普通 Cube，不会自动成为视线阻挡物。
            Physics.SyncTransforms();
            foreach (FogDemoObstacle obstacle in GetComponentsInChildren<FogDemoObstacle>())
            {
                obstacle.Rasterize(grid);
            }

            world.AddRevealer(Player);
            world.AddRevealer(Beacon);
            Beacon.gameObject.SetActive(false);
            world.Initialize(grid);
            mapTexture = new Texture2D(grid.Width, grid.Depth, TextureFormat.RGBA32, false, true);
            mapTexture.filterMode = FilterMode.Point;
            mapTexture.name = "Logical visibility debug map";
            mapPixels = new Color32[grid.Visible.Length];
        }

        private void Start()
        {
            VisualElement root = Hud.rootVisualElement;
            root.AddToClassList("document-root");
            stats = root.Q<Label>("stats");
            mode = root.Q<Label>("mode");
            minimap = root.Q<Image>("minimap");
            minimap.image = mapTexture;
            root.Q<Label>("title").text = ElevatedTerrain ? "02 / HEIGHT & SIGHT" : "01 / WALLS & SHADOWS";
            root.Q<Label>("subtitle").text = ElevatedTerrain
                ? "The same grid. Terrain and wall height now intercept the sight line."
                : "Flat ground. Every wall blocks sight, regardless of its visual height.";
            overviewButton = root.Q<Button>("overview");
            heightButton = root.Q<Button>("height");
            beaconButton = root.Q<Button>("beacon");
            overviewButton.clicked += ToggleOverview;
            heightButton.clicked += ToggleHeight;
            beaconButton.clicked += ToggleBeacon;
            root.Q<Button>("reset").clicked += ResetFog;
            root.Q<Button>("west").clicked += MoveWest;
            root.Q<Button>("summit").clicked += MoveSummit;
            root.Q<Button>("east").clicked += MoveEast;
            uiReady = true;
            UpdateHud();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                Vector2 direction = Vector2.zero;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                {
                    direction.y += 1f;
                }

                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                {
                    direction.y -= 1f;
                }

                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                {
                    direction.x += 1f;
                }

                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                {
                    direction.x -= 1f;
                }

                Vector2 movement = direction.normalized * (5f * Time.deltaTime);
                TryMove(Player.transform.position + new Vector3(movement.x, 0f, 0f));
                TryMove(Player.transform.position + new Vector3(0f, 0f, movement.y));
                if (keyboard.rKey.wasPressedThisFrame)
                {
                    ResetFog();
                }

                if (keyboard.fKey.wasPressedThisFrame)
                {
                    ToggleOverview();
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame && !IsPointerOverHud(mouse.position.ReadValue()))
            {
                Ray ray = DemoCamera.ScreenPointToRay(mouse.position.ReadValue());
                if (GroundCollider.Raycast(ray, out RaycastHit hit, 500f))
                {
                    Teleport(hit.point.x, hit.point.z);
                }
            }

            hudElapsed += Time.deltaTime;
            if (uiReady && hudElapsed >= 0.2f)
            {
                UpdateHud();
                hudElapsed = 0f;
            }
        }

        public void Teleport(float x, float z)
        {
            TryMove(new Vector3(x, 0f, z));
            world.Tick(0.2f);
        }

        private bool IsPointerOverHud(Vector2 screenPoint)
        {
            VisualElement root = Hud.rootVisualElement;
            Vector2 panelPoint = RuntimePanelUtils.ScreenToPanel(root.panel,
                new Vector2(screenPoint.x, Screen.height - screenPoint.y));
            VisualElement picked = root.panel.Pick(panelPoint);
            return picked != null && picked != root;
        }

        private void TryMove(Vector3 point)
        {
            const float margin = 0.3f;
            for (int z = -1; z <= 1; z += 2)
            {
                for (int x = -1; x <= 1; x += 2)
                {
                    Vector3 corner = point + new Vector3(x * margin, 0f, z * margin);
                    if (!world.Grid.WorldToCell(corner, out int cellX, out int cellZ)
                        || world.Grid.Blocked[cellX + cellZ * world.Grid.Width])
                    {
                        return;
                    }
                }
            }

            point.y = FogDemoTerrain.Height(point.x, point.z, ElevatedTerrain);
            Player.transform.position = point;
        }

        private void ToggleOverview()
        {
            world.DebugOverview = !world.DebugOverview;
            UpdateHud();
        }

        private void ToggleHeight()
        {
            world.UseHeight = !world.UseHeight;
            ResetFog();
        }

        private void ToggleBeacon()
        {
            Beacon.gameObject.SetActive(!Beacon.gameObject.activeSelf);
            world.Tick(0.2f);
            UpdateHud();
        }

        private void ResetFog()
        {
            world.ResetExploration();
            UpdateHud();
        }

        private void MoveWest()
        {
            Teleport(-13f, -8f);
        }

        private void MoveSummit()
        {
            Teleport(2f, 0f);
        }

        private void MoveEast()
        {
            Teleport(15f, 8f);
        }

        private void UpdateHud()
        {
            if (!uiReady)
            {
                return;
            }

            mode.text = world.UseHeight ? "HEIGHT-AWARE LOS" : "PLANAR LOS";
            overviewButton.text = world.DebugOverview ? "Fog: OFF [F]" : "Fog: ON [F]";
            heightButton.text = world.UseHeight ? "Height: ON" : "Height: OFF";
            beaconButton.text = Beacon.gameObject.activeSelf ? "Ally beacon: ON" : "Ally beacon: OFF";
            float total = world.Grid.Visible.Length;
            stats.text = $"Visible  {100f * world.VisibleCells / total:0.0}%     Explored  {100f * world.ExploredCells / total:0.0}%\n"
                + $"96 x 80 cells / 0.5 m     Update {world.LastUpdateMilliseconds:0.00} ms / 10 Hz\n"
                + $"Eye Y  {Player.EyePosition.y:0.0} m     Range  {Player.Radius:0.0} m";
            for (int i = 0; i < mapPixels.Length; i++)
            {
                Color32 color = new Color32(12, 20, 30, 255);
                if (world.Grid.Explored[i])
                {
                    color = new Color32(45, 65, 73, 255);
                }

                if (world.Grid.Visible[i])
                {
                    color = world.Grid.Blocked[i] ? new Color32(224, 171, 100, 255) : new Color32(99, 205, 177, 255);
                }

                mapPixels[i] = color;
            }

            if (world.Grid.WorldToCell(Player.transform.position, out int x, out int z))
            {
                mapPixels[x + z * world.Grid.Width] = new Color32(255, 255, 255, 255);
            }

            mapTexture.SetPixels32(mapPixels);
            mapTexture.Apply(false, false);
        }

        private void OnDestroy()
        {
            Destroy(mapTexture);
        }
    }
}
