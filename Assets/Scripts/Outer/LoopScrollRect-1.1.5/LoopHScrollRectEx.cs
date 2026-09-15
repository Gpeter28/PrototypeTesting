using global::System;
using global::System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Peter28.System.LoopScrollSystem
{
    [AddComponentMenu("UI/Pooled Loop Horizontal Scroll Rect")]
    [DisallowMultipleComponent]
    public sealed class LoopHScrollRectEx : LoopHorizontalScrollRectMulti
    {
        public bool UseMultiPrefabs;
        public List<LoopScrollRectPrefab> PrefabItems = new List<LoopScrollRectPrefab>();
        public LoopScrollRectPoolSource Pool { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            totalCount = 0;
            if (content != null && PrefabItems.Count > 0)
            {
                Init();
            }
        }

        public void Init()
        {
            if (Pool != null)
            {
                return;
            }
            Pool = new LoopScrollRectPoolSource(this, PrefabItems, UseMultiPrefabs);
            prefabSource = Pool;
            dataSource = Pool;
            totalCount = 0;
        }

        public void SetInitCallback(Action<string, GameObject> callback)
        {
            Init();
            Pool.OnInitCallback = callback;
        }

        public void SetRefreshCallback(Action<GameObject, int> callback)
        {
            Init();
            Pool.OnRefreshCallback = callback;
        }

        public void SetSelectTypeCallback(Func<int, string> callback)
        {
            Init();
            Pool.OnSelectTypeCallback = callback;
        }

        public void SetCalcSizeCallback(Func<int, int, float> callback)
        {
            Init();
            Pool.OnCalcSizeCallback = callback;
            sizeHelper = callback == null ? null : Pool;
        }

        public void SetReturnCallback(Action<GameObject> callback)
        {
            Init();
            Pool.OnReturnCallback = callback;
        }

        public GameObject GetPrefabObject(string key)
        {
            Init();
            return Pool.GetPrefabObject(key);
        }

        public void Dispose()
        {
            if (Pool == null)
            {
                return;
            }
            StopMovement();
            ClearCells();
            Pool.Dispose();
            Pool = null;
            prefabSource = null;
            dataSource = null;
            sizeHelper = null;
        }

        protected override void OnDestroy()
        {
            Pool?.Dispose();
            Pool = null;
            base.OnDestroy();
        }
    }
}
