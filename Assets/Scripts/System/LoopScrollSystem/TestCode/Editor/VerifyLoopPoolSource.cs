using global::System;
using global::System.Collections.Generic;
using Peter28.System.LoopScrollSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Peter28.System.LoopScrollSystem
{
    public static class VerifyLoopPoolSource
    {
        public static string Main()
        {
            if (!Application.isPlaying)
            {
                throw new InvalidOperationException("Run this verification in Play mode.");
            }
            for (int variant = 0; variant < 4; variant++)
            {
                bool horizontal = variant % 2 == 1;
                bool multi = variant >= 2;
                GameObject root = new GameObject("Pool verification", typeof(RectTransform));
                root.SetActive(false);
                try
                {
                    RectTransform viewport = root.GetComponent<RectTransform>();
                    viewport.sizeDelta = new Vector2(100f, 100f);
                    RectTransform content = MakeRect("Content", root.transform);
                    GridLayoutGroup layout = content.gameObject.AddComponent<GridLayoutGroup>();
                    layout.cellSize = new Vector2(20f, 20f);
                    layout.constraint = horizontal ? GridLayoutGroup.Constraint.FixedRowCount : GridLayoutGroup.Constraint.FixedColumnCount;
                    layout.constraintCount = 1;
                    layout.startAxis = horizontal ? GridLayoutGroup.Axis.Vertical : GridLayoutGroup.Axis.Horizontal;
                    ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
                    fitter.horizontalFit = horizontal ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
                    fitter.verticalFit = horizontal ? ContentSizeFitter.FitMode.Unconstrained : ContentSizeFitter.FitMode.PreferredSize;
                    List<LoopScrollRectPrefab> entries = new List<LoopScrollRectPrefab>();
                    foreach (string key in new[] { "A", "B" })
                    {
                        RectTransform template = MakeRect(key, root.transform);
                        LayoutElement element = template.gameObject.AddComponent<LayoutElement>();
                        element.preferredWidth = 20f;
                        element.preferredHeight = 20f;
                        template.gameObject.SetActive(false);
                        entries.Add(new LoopScrollRectPrefab
                        {
                            Key = key,
                            Prefab = template.gameObject
                        });
                    }
                    LoopScrollRectMulti scroll;
                    LoopScrollRectPoolSource pool;
                    if (horizontal)
                    {
                        LoopHScrollRectEx wrapper = root.AddComponent<LoopHScrollRectEx>();
                        wrapper.content = content;
                        wrapper.viewport = viewport;
                        wrapper.horizontal = true;
                        wrapper.vertical = false;
                        wrapper.UseMultiPrefabs = multi;
                        wrapper.PrefabItems = entries;
                        wrapper.Init();
                        wrapper.SetCalcSizeCallback(Size);
                        scroll = wrapper;
                        pool = wrapper.Pool;
                    }
                    else
                    {
                        LoopVScrollRectEx wrapper = root.AddComponent<LoopVScrollRectEx>();
                        wrapper.content = content;
                        wrapper.viewport = viewport;
                        wrapper.horizontal = false;
                        wrapper.vertical = true;
                        wrapper.UseMultiPrefabs = multi;
                        wrapper.PrefabItems = entries;
                        wrapper.Init();
                        wrapper.SetCalcSizeCallback(Size);
                        scroll = wrapper;
                        pool = wrapper.Pool;
                    }
                    int initialized = 0;
                    pool.OnInitCallback = (key, cell) =>
                    {
                        initialized++;
                    };
                    pool.OnRefreshCallback = (cell, index) =>
                    {
                        cell.name = "Renamed " + index;
                    };
                    pool.OnSelectTypeCallback = SelectType;
                    root.SetActive(true);
                    GameObject first = pool.GetObject(0);
                    GameObject second = pool.GetObject(1);
                    pool.ProvideData(first.transform, 99);
                    pool.ReturnObject(first.transform);
                    pool.ReturnObject(second.transform);
                    Require(pool.IdleCount == 2 && initialized == 2, "Creation and return counts");
                    GameObject reused = pool.GetObject(0);
                    Require(reused == (multi ? first : second), "LIFO / type routing survives rename");
                    pool.ReturnObject(reused.transform);
                    bool rejected = false;
                    try
                    {
                        pool.ReturnObject(reused.transform);
                    }
                    catch (InvalidOperationException)
                    {
                        rejected = true;
                    }
                    Require(rejected && pool.IdleCount == 2, "Duplicate return rejected without corrupting pool");
                    Require(pool.GetItemsSize(2, 5) == 60f, "1.1.5 size callback");
                    scroll.totalCount = 1000;
                    scroll.RefillCells();
                    Require(content.childCount > 0 && pool.CreatedCount < 30, "Wrapper fills bounded cells");
                    scroll.ClearCells();
                    int created = pool.CreatedCount;
                    Require(pool.IdleCount == created, "Clear returns all wrapper cells");
                    scroll.totalCount = 1000;
                    scroll.RefillCells();
                    Require(pool.CreatedCount == created, "Refill reuses objects");
                    if (horizontal)
                    {
                        ((LoopHScrollRectEx)scroll).Dispose();
                    }
                    else
                    {
                        ((LoopVScrollRectEx)scroll).Dispose();
                    }
                    Require(pool.IdleCount == 0 && scroll.prefabSource == null, "Dispose releases pool and detaches source");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
            return "PASS: vertical/horizontal x single/multiple prefabs; allocation, reuse, rename, duplicate return, size callback, refill, dispose.";
        }

        private static RectTransform MakeRect(string name, Transform parent)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = rect.anchorMin;
            rect.sizeDelta = new Vector2(100f, 100f);
            return rect;
        }

        private static string SelectType(int index)
        {
            return index % 2 == 0 ? "A" : "B";
        }

        private static float Size(int start, int end)
        {
            return Mathf.Max(0, end - start) * 20f;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
