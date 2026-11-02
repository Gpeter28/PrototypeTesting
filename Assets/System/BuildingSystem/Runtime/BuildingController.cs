using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Peter28.System.BuildingSystem
{
    public sealed class BuildingController : MonoBehaviour
    {
        public Camera View;
        public Material[] Materials;
        public Material Trim;
        public BuildPreview Preview;
        public BuildKind Selected { get; private set; }
        public int Rotation { get; private set; }
        public int Level { get; private set; }
        public bool MenuOpen { get; private set; }
        public bool HasTarget { get; private set; }
        public bool CanPlace { get; private set; }
        public bool Suspended { get; private set; }
        public Vector3Int TargetCell { get; private set; }
        public string Reason { get; private set; } = "移动鼠标，选择建造位置";
        public string Notice { get; private set; } = "按住 Tab 打开圆形建造菜单";
        public int Count { get; private set; }
        public readonly List<BuildPiece> Pieces = new List<BuildPiece>();
        private readonly List<BuildPiece> redo = new List<BuildPiece>();
        private Transform placedRoot;

        public string SavePath
        {
            get
            {
                return global::System.IO.Path.Combine(Application.persistentDataPath, "BuildingPrototype.json");
            }
        }

        private void Awake()
        {
            placedRoot = new GameObject("Placed buildings / 实体建筑").transform;
            placedRoot.SetParent(transform, false);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard == null || mouse == null)
            {
                return;
            }
            MenuOpen = keyboard.tabKey.isPressed;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Suspended = !Suspended;
                Notice = Suspended ? "建造已暂停 · Esc 恢复" : "建造已恢复";
            }
            if (keyboard.f5Key.wasPressedThisFrame)
            {
                SaveMap();
            }
            if (keyboard.f9Key.wasPressedThisFrame)
            {
                LoadMap();
            }
            if (MenuOpen || Suspended)
            {
                Preview.Hide();
                return;
            }
            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                Select(BuildKind.Floor);
            }
            if (keyboard.digit2Key.wasPressedThisFrame)
            {
                Select(BuildKind.Wall);
            }
            if (keyboard.digit3Key.wasPressedThisFrame)
            {
                Select(BuildKind.Ramp);
            }
            if (keyboard.digit4Key.wasPressedThisFrame)
            {
                Select(BuildKind.Pillar);
            }
            if (keyboard.rKey.wasPressedThisFrame)
            {
                Rotation = (Rotation + 1) % 4;
            }
            if (keyboard.eKey.wasPressedThisFrame)
            {
                Level = Mathf.Min(Level + 1, 4);
            }
            if (keyboard.qKey.wasPressedThisFrame)
            {
                Level = Mathf.Max(Level - 1, 0);
            }
            if (keyboard.zKey.wasPressedThisFrame)
            {
                UndoPlacement();
            }
            if (keyboard.yKey.wasPressedThisFrame)
            {
                RedoPlacement();
            }
            Vector2 pointer = mouse.position.ReadValue();
            if (pointer.x < 0f || pointer.y < 0f || pointer.x > Screen.width || pointer.y > Screen.height)
            {
                HasTarget = false;
                CanPlace = false;
                Reason = "将鼠标移入游戏画面开始建造";
                Preview.Hide();
                return;
            }
            UpdateTarget(View.ScreenPointToRay(pointer));
            if (HasTarget)
            {
                Preview.Show(Selected, TargetCell, Rotation, CanPlace);
            }
            else
            {
                Preview.Hide();
            }
            if (mouse.leftButton.wasPressedThisFrame && HasTarget)
            {
                TryPlace(new BuildRecord(Selected, TargetCell, Rotation));
            }
            if (mouse.rightButton.wasPressedThisFrame)
            {
                RemoveUnderPointer(View.ScreenPointToRay(mouse.position.ReadValue()));
            }
        }

        public void Select(BuildKind kind)
        {
            Selected = kind;
        }

        public void UpdateTarget(Ray ray)
        {
            Plane plane = new Plane(Vector3.up, Vector3.up * Level * BuildGeometry.CellSize);
            HasTarget = plane.Raycast(ray, out float distance) && distance < 200f;
            if (!HasTarget)
            {
                CanPlace = false;
                Reason = "鼠标没有指向建造平面";
                return;
            }
            Vector3 point = ray.GetPoint(distance);
            TargetCell = new Vector3Int(Mathf.RoundToInt(point.x / 3f), Level, Mathf.RoundToInt(point.z / 3f));
            CanPlace = Validate(new BuildRecord(Selected, TargetCell, Rotation), out string reason);
            Reason = reason;
        }

        public bool Validate(BuildRecord record, out string reason)
        {
            if (record == null || record.Format != 1 || !global::System.Enum.IsDefined(typeof(BuildKind), record.Kind)
                || record.Rotation < 0 || record.Rotation > 3 || record.Cell.y < 0 || record.Cell.y > 4)
            {
                reason = "建筑数据无效";
                return false;
            }
            if (Mathf.Abs(record.Cell.x) > 6 || Mathf.Abs(record.Cell.z) > 6)
            {
                reason = "超出建造区域";
                return false;
            }
            foreach (BuildPiece piece in Pieces)
            {
                if (SameSlot(piece.Record, record))
                {
                    reason = "这个位置已经有同类建筑";
                    return false;
                }
            }
            if (!HasSupport(record))
            {
                reason = record.Cell.y == 0 ? "需要平整、可建造的地面" : "缺少支撑：先建下层墙 / 柱 / 坡道";
                return false;
            }
            Quaternion rotation = Quaternion.Euler(0f, record.Rotation * 90f, 0f);
            Vector3 center = (Vector3)record.Cell * 3f + rotation * BuildGeometry.Center(record.Kind);
            Vector3 half = BuildGeometry.Size(record.Kind) * 0.5f - Vector3.one * 0.035f;
            Collider[] overlaps = Physics.OverlapBox(center, half, rotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (Collider overlap in overlaps)
            {
                if (overlap.GetComponentInParent<BuildSurface>() != null)
                {
                    continue;
                }
                BuildPiece existing = overlap.GetComponentInParent<BuildPiece>();
                if (existing != null && existing.Record.Cell.y == record.Cell.y
                    && (existing.Record.Kind == BuildKind.Floor || record.Kind == BuildKind.Floor))
                {
                    // A floor is the intended support for walls, stairs and pillars on the same level.
                    continue;
                }
                reason = "与建筑或场景障碍物重叠";
                return false;
            }
            reason = "可以建造 · 左键确认";
            return true;
        }

        public bool HasSupport(BuildRecord record)
        {
            Queue<BuildRecord> pending = new Queue<BuildRecord>();
            HashSet<BuildRecord> visited = new HashSet<BuildRecord>();
            pending.Enqueue(record);
            while (pending.Count > 0)
            {
                BuildRecord current = pending.Dequeue();
                if (!visited.Add(current))
                {
                    continue;
                }
                if (current.Cell.y == 0 && HasGround(current.Cell))
                {
                    return true;
                }
                foreach (BuildPiece piece in Pieces)
                {
                    BuildRecord support = piece.Record;
                    bool floorUnderObject = current.Kind != BuildKind.Floor && support.Cell == current.Cell && support.Kind == BuildKind.Floor;
                    bool below = support.Cell == current.Cell - Vector3Int.up && support.Kind != BuildKind.Floor;
                    Vector3Int delta = support.Cell - current.Cell;
                    bool adjacentFloor = current.Kind == BuildKind.Floor && support.Kind == BuildKind.Floor
                        && delta.y == 0 && Mathf.Abs(delta.x) + Mathf.Abs(delta.z) == 1;
                    if (floorUnderObject || below || adjacentFloor)
                    {
                        pending.Enqueue(support);
                    }
                }
            }
            return false;
        }

        private bool HasGround(Vector3Int cell)
        {
            if (cell.y == 0)
            {
                for (int x = -1; x <= 1; x++)
                {
                    for (int z = -1; z <= 1; z++)
                    {
                        Vector3 origin = (Vector3)cell * 3f + new Vector3(x * 1.35f, 2f, z * 1.35f);
                        bool found = false;
                        foreach (RaycastHit hit in Physics.RaycastAll(origin, Vector3.down, 2.15f, ~0, QueryTriggerInteraction.Ignore))
                        {
                            BuildSurface surface = hit.collider.GetComponentInParent<BuildSurface>();
                            if (surface != null && surface.AllowsBuilding && hit.normal.y > 0.98f && Mathf.Abs(hit.point.y) < 0.12f)
                            {
                                found = true;
                                break;
                            }
                        }
                        if (!found)
                        {
                            return false;
                        }
                    }
                }
                return true;
            }
            return false;
        }

        public static bool SameSlot(BuildRecord a, BuildRecord b)
        {
            if (a.Kind != b.Kind)
            {
                return false;
            }
            if (a.Kind != BuildKind.Wall)
            {
                return a.Cell == b.Cell;
            }
            Vector3 aCenter = (Vector3)a.Cell * 3f + Quaternion.Euler(0f, a.Rotation * 90f, 0f) * BuildGeometry.Center(a.Kind);
            Vector3 bCenter = (Vector3)b.Cell * 3f + Quaternion.Euler(0f, b.Rotation * 90f, 0f) * BuildGeometry.Center(b.Kind);
            return (aCenter - bCenter).sqrMagnitude < 0.001f;
        }

        public bool TryPlace(BuildRecord record)
        {
            Physics.SyncTransforms();
            if (!Validate(record, out string reason))
            {
                Notice = reason;
                return false;
            }
            foreach (BuildPiece discarded in redo)
            {
                Destroy(discarded.gameObject);
            }
            redo.Clear();
            CreatePiece(record);
            Notice = "建造完成 · Z 撤销 / 右键拆除";
            return true;
        }

        private BuildPiece CreatePiece(BuildRecord record)
        {
            GameObject root = BuildGeometry.Create(record.Kind, Materials[(int)record.Kind], Trim, false);
            root.transform.SetParent(placedRoot, false);
            root.transform.SetPositionAndRotation((Vector3)record.Cell * 3f, Quaternion.Euler(0f, record.Rotation * 90f, 0f));
            BuildPiece piece = root.AddComponent<BuildPiece>();
            piece.Record = record;
            Pieces.Add(piece);
            Count = Pieces.Count;
            Physics.SyncTransforms();
            return piece;
        }

        public void UndoPlacement()
        {
            if (Pieces.Count == 0)
            {
                return;
            }
            if (TryRemove(Pieces[Pieces.Count - 1]))
            {
                Notice = "已撤销 · Y 重做";
            }
        }

        public void RedoPlacement()
        {
            if (redo.Count == 0)
            {
                return;
            }
            BuildPiece piece = redo[redo.Count - 1];
            Physics.SyncTransforms();
            if (!Validate(piece.Record, out string reason))
            {
                Notice = "无法重做：" + reason;
                return;
            }
            redo.RemoveAt(redo.Count - 1);
            piece.gameObject.SetActive(true);
            Pieces.Add(piece);
            Count = Pieces.Count;
            Notice = "已重做";
        }

        public bool TryRemove(BuildPiece piece)
        {
            int index = Pieces.IndexOf(piece);
            if (piece == null || index < 0)
            {
                return false;
            }
            Pieces.Remove(piece);
            foreach (BuildPiece dependent in Pieces)
            {
                if (dependent.Record.Cell.y > 0 && !HasSupport(dependent.Record))
                {
                    Pieces.Insert(index, piece);
                    Notice = "该建筑正在提供支撑，请先拆除上层结构";
                    return false;
                }
            }
            piece.gameObject.SetActive(false);
            redo.Add(piece);
            Count = Pieces.Count;
            return true;
        }

        private void RemoveUnderPointer(Ray ray)
        {
            if (Physics.Raycast(ray, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore))
            {
                BuildPiece piece = hit.collider.GetComponentInParent<BuildPiece>();
                if (piece != null)
                {
                    if (TryRemove(piece))
                    {
                        Notice = "已拆除 · Y 恢复";
                    }
                }
            }
        }

        public string ExportJson()
        {
            BuildMap map = new BuildMap();
            foreach (BuildPiece piece in Pieces)
            {
                map.Pieces.Add(piece.Record);
            }
            map.Pieces.Sort(CompareRecords);
            return JsonUtility.ToJson(map, true);
        }

        private static int CompareRecords(BuildRecord a, BuildRecord b)
        {
            int result = a.Cell.y.CompareTo(b.Cell.y);
            if (result == 0)
            {
                result = a.Cell.x.CompareTo(b.Cell.x);
            }
            if (result == 0)
            {
                result = a.Cell.z.CompareTo(b.Cell.z);
            }
            if (result == 0)
            {
                result = a.Kind.CompareTo(b.Kind);
            }
            if (result == 0)
            {
                result = a.Rotation.CompareTo(b.Rotation);
            }
            return result;
        }

        public bool ImportJson(string json)
        {
            BuildMap map;
            try
            {
                map = JsonUtility.FromJson<BuildMap>(json);
            }
            catch (global::System.Exception)
            {
                Notice = "地图格式错误，保留当前地图";
                return false;
            }
            if (map == null || map.Version != 1 || map.Pieces == null || map.Pieces.Count > 3000)
            {
                Notice = "不支持的地图数据，保留当前地图";
                return false;
            }
            List<BuildPiece> original = new List<BuildPiece>(Pieces);
            foreach (BuildPiece piece in original)
            {
                piece.gameObject.SetActive(false);
            }
            Pieces.Clear();
            bool valid = true;
            List<BuildRecord> pending = new List<BuildRecord>(map.Pieces);
            while (pending.Count > 0 && valid)
            {
                int remaining = pending.Count;
                for (int i = pending.Count - 1; i >= 0; i--)
                {
                    BuildRecord record = pending[i];
                    Physics.SyncTransforms();
                    if (Validate(record, out _))
                    {
                        CreatePiece(record);
                        pending.RemoveAt(i);
                    }
                }
                if (pending.Count == remaining)
                {
                    valid = false;
                    Validate(pending[0], out string reason);
                    Notice = "地图无效，已恢复当前地图：" + reason;
                }
            }
            if (!valid)
            {
                foreach (BuildPiece piece in Pieces)
                {
                    piece.gameObject.SetActive(false);
                    Destroy(piece.gameObject);
                }
                Pieces.Clear();
                foreach (BuildPiece piece in original)
                {
                    piece.gameObject.SetActive(true);
                    Pieces.Add(piece);
                }
                Count = Pieces.Count;
                return false;
            }
            foreach (BuildPiece piece in original)
            {
                Destroy(piece.gameObject);
            }
            foreach (BuildPiece piece in redo)
            {
                Destroy(piece.gameObject);
            }
            redo.Clear();
            Count = Pieces.Count;
            Notice = "地图已载入，共 " + Count + " 个建筑";
            return true;
        }

        public void SaveMap()
        {
            try
            {
                global::System.IO.File.WriteAllText(SavePath, ExportJson());
                Notice = "已保存地图 · F9 载入";
            }
            catch (global::System.Exception exception)
            {
                Notice = "保存失败：" + exception.Message;
            }
        }

        public void LoadMap()
        {
            try
            {
                if (!global::System.IO.File.Exists(SavePath))
                {
                    Notice = "尚无地图存档，请先按 F5";
                    return;
                }
                ImportJson(global::System.IO.File.ReadAllText(SavePath));
            }
            catch (global::System.Exception exception)
            {
                Notice = "载入失败：" + exception.Message;
            }
        }
    }
}
