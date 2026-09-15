using global::System;
using global::System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Peter28.System.LoopScrollSystem
{
    public sealed class LoopScrollRectPoolSource : LoopScrollPrefabSource, LoopScrollMultiDataSource, LoopScrollDataSource, LoopScrollSizeHelper, IDisposable
    {
        private readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        private readonly Stack<Transform> singlePool = new Stack<Transform>();
        private readonly Dictionary<string, Stack<Transform>> multiPool = new Dictionary<string, Stack<Transform>>();
        private readonly Dictionary<Transform, string> owners = new Dictionary<Transform, string>();
        private readonly HashSet<Transform> idle = new HashSet<Transform>();
        private readonly bool useMultiPrefabs;
        private readonly string singleKey;
        private readonly Transform poolRoot;
        private bool disposed;

        public Action<string, GameObject> OnInitCallback
        {
            get; set;
        }
        public Action<GameObject, int> OnRefreshCallback
        {
            get; set;
        }
        public Func<int, string> OnSelectTypeCallback
        {
            get; set;
        }
        public Func<int, int, float> OnCalcSizeCallback
        {
            get; set;
        }
        public Action<GameObject> OnReturnCallback
        {
            get; set;
        }
        public int CreatedCount
        {
            get; private set;
        }
        public int AcquireCount
        {
            get; private set;
        }
        public int ReturnCount
        {
            get; private set;
        }
        public int IdleCount
        {
            get
            {
                return idle.Count;
            }
        }

        public LoopScrollRectPoolSource(LoopScrollRectBase scroll, IList<LoopScrollRectPrefab> entries, bool multi)
        {
            if (scroll == null || scroll.content == null)
            {
                throw new ArgumentException("Assign the scroll Content before initializing its pool.");
            }
            if (entries == null || entries.Count == 0)
            {
                throw new ArgumentException("Configure at least one cell prefab.");
            }
            useMultiPrefabs = multi;
            foreach (LoopScrollRectPrefab entry in entries)
            {
                if (entry == null || entry.Prefab == null || entry.Prefab.GetComponent<RectTransform>() == null)
                {
                    throw new ArgumentException("Each cell prefab must contain a RectTransform.");
                }
                string key = string.IsNullOrWhiteSpace(entry.Key) ? entry.Prefab.name : entry.Key;
                if (prefabs.ContainsKey(key))
                {
                    throw new ArgumentException("Duplicate prefab key: " + key);
                }
                prefabs.Add(key, entry.Prefab);
                multiPool.Add(key, new Stack<Transform>());
            }
            singleKey = string.IsNullOrWhiteSpace(entries[0].Key) ? entries[0].Prefab.name : entries[0].Key;
            // Scene templates must not participate in the live Content layout.
            foreach (GameObject prefab in prefabs.Values)
            {
                if (prefab.transform.IsChildOf(scroll.content))
                {
                    prefab.SetActive(false);
                    prefab.transform.SetParent(scroll.transform, false);
                }
            }

            // 也可以不创建一个新的  直接放在原先的Content下  都可以
            poolRoot = new GameObject("Loop Pool", typeof(RectTransform)).transform;
            poolRoot.SetParent(scroll.transform, false);
            poolRoot.gameObject.SetActive(false);
        }

        public GameObject GetObject(int index)
        {
            EnsureAlive();
            string key = singleKey;
            if (useMultiPrefabs)
            {
                if (OnSelectTypeCallback == null)
                {
                    throw new InvalidOperationException("Set the prefab type callback before filling a multi-prefab scroll.");
                }
                key = OnSelectTypeCallback(index);
            }
            if (key == null || !prefabs.ContainsKey(key))
            {
                throw new ArgumentException("Unknown cell prefab key: " + key);
            }
            Stack<Transform> pool = useMultiPrefabs ? multiPool[key] : singlePool;
            Transform cell = null;
            while (pool.Count > 0 && cell == null)
            {
                cell = pool.Pop();
                idle.Remove(cell);
                if (cell == null)
                {
                    owners.Remove(cell);
                }
            }

            if (cell == null)
            {
                cell = UnityEngine.Object.Instantiate(prefabs[key], poolRoot).transform;
                cell.name = key;
                owners.Add(cell, key);
                CreatedCount++;
                try
                {
                    OnInitCallback?.Invoke(key, cell.gameObject);
                }
                catch
                {
                    owners.Remove(cell);
                    DestroyCell(cell.gameObject);
                    throw;
                }
            }
            AcquireCount++;
            cell.gameObject.SetActive(true);
            return cell.gameObject;
        }

        public void ReturnObject(Transform cell)
        {
            EnsureAlive();
            if (cell == null || !owners.TryGetValue(cell, out string key))
            {
                throw new ArgumentException("Cannot return a cell owned by another pool.");
            }
            if (idle.Contains(cell))
            {
                throw new InvalidOperationException("This cell has already been returned.");
            }
            try
            {
                OnReturnCallback?.Invoke(cell.gameObject);
            }
            finally
            {
                cell.gameObject.SetActive(false);
                cell.SetParent(poolRoot, false);
                idle.Add(cell);
                Stack<Transform> pool = useMultiPrefabs ? multiPool[key] : singlePool;
                pool.Push(cell);
                ReturnCount++;
            }
        }

        public void ProvideData(Transform cell, int index)
        {
            EnsureAlive();
            if (OnRefreshCallback == null)
            {
                throw new InvalidOperationException("Set the refresh callback before filling the scroll.");
            }
            OnRefreshCallback(cell.gameObject, index);
        }

        public float GetItemsSize(int itemStart, int itemEnd)
        {
            EnsureAlive();
            if (OnCalcSizeCallback == null)
            {
                throw new InvalidOperationException("No size callback has been configured.");
            }
            return OnCalcSizeCallback(itemStart, itemEnd);
        }

        public GameObject GetPrefabObject(string key)
        {
            EnsureAlive();
            return prefabs[key];
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            foreach (Transform cell in owners.Keys)
            {
                if (cell != null)
                {
                    cell.gameObject.SetActive(false);
                    DestroyCell(cell.gameObject);
                }
            }
            owners.Clear();
            idle.Clear();
            singlePool.Clear();
            multiPool.Clear();
            prefabs.Clear();
            if (poolRoot != null)
            {
                DestroyCell(poolRoot.gameObject);
            }
            OnInitCallback = null;
            OnRefreshCallback = null;
            OnSelectTypeCallback = null;
            OnCalcSizeCallback = null;
            OnReturnCallback = null;
        }

        private void EnsureAlive()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(LoopScrollRectPoolSource));
            }
        }

        private static void DestroyCell(GameObject cell)
        {
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(cell);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(cell);
            }
        }
    }
}
