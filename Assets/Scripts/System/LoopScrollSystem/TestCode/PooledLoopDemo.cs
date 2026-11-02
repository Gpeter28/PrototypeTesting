using global::System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Peter28.System.LoopScrollSystem
{
    public sealed class PooledLoopDemo : MonoBehaviour, LoopScrollPrefabSource, LoopScrollDataSource
    {
        public LoopScrollRect Scroll;
        public GameObject Template;
        public Transform PoolRoot;
        public Text Status;
        public int DataCount = 1000;
        private readonly Stack<Transform> pool = new Stack<Transform>();
        private readonly Dictionary<Transform, Text> labels = new Dictionary<Transform, Text>();
        private bool initialized;
        private bool infinite;
        private int lastBindings = -1;

        public int Created
        {
            get; private set;
        }
        public int Acquired
        {
            get; private set;
        }
        public int Returned
        {
            get; private set;
        }
        public int Bindings
        {
            get; private set;
        }
        public int IdleCount
        {
            get
            {
                return pool.Count;
            }
        }

        private void Start()
        {
            Scroll.prefabSource = this;
            Scroll.dataSource = this;
            initialized = true;
            Reload();
        }

        public GameObject GetObject(int index)
        {
            Acquired++;
            Transform cell;
            if (pool.Count > 0)
            {
                cell = pool.Pop();
            }
            else
            {
                cell = Instantiate(Template, PoolRoot).transform;
                Created++;
                cell.name = "Cell " + Created.ToString("D3");
                labels.Add(cell, cell.GetComponentInChildren<Text>(true));
            }
            cell.gameObject.SetActive(true);
            return cell.gameObject;
        }

        public void ReturnObject(Transform cell)
        {
            Returned++;
            cell.gameObject.SetActive(false);
            cell.SetParent(PoolRoot, false);
            pool.Push(cell);
        }

        public void ProvideData(Transform cell, int index)
        {
            Bindings++;
            int item = ((index % DataCount) + DataCount) % DataCount;
            labels[cell].text = "Item " + (item + 1).ToString("D4") + "\n" + cell.name;
            cell.GetComponent<Image>().color = Color.Lerp(new Color(0.1f, 0.22f, 0.3f), new Color(0.3f, 0.21f, 0.4f), item % 5 / 4f);
        }

        private void Update()
        {
            if (Bindings != lastBindings)
            {
                UpdateStatus();
            }
        }

        public void Clear()
        {
            if (!initialized)
            {
                return;
            }
            Scroll.StopMovement();
            Scroll.ClearCells();
            UpdateStatus();
        }

        public void Reload()
        {
            if (!initialized)
            {
                return;
            }
            Scroll.totalCount = infinite ? -1 : DataCount;
            Scroll.RefillCells();
            UpdateStatus();
        }

        public void JumpMiddle()
        {
            Scroll.totalCount = infinite ? -1 : DataCount;
            Scroll.RefillCells(DataCount / 2);
            UpdateStatus();
        }

        public void ToggleInfinite()
        {
            infinite = !infinite;
            Clear();
            Reload();
        }

        private void UpdateStatus()
        {
            lastBindings = Bindings;
            Status.text = (infinite ? "INFINITE / repeating 1000 records" : "FINITE / 1000 records") +
                "\nCreated: " + Created + "   Idle pool: " + IdleCount + "   Get: " + Acquired +
                "   Return: " + Returned + "   Bind: " + Bindings;
        }
    }
}
