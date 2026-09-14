using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.InventorySystem
{
    public static class VerifyInventoryDemo
    {
        public static string Main()
        {
            InventoryScrollDemo demo = UnityEngine.Object.FindAnyObjectByType<InventoryScrollDemo>();
            if (!Application.isPlaying || demo == null)
            {
                throw new InvalidOperationException("Run UIScene in Play mode first.");
            }
            VirtualInventoryGrid grid = demo.Grid;
            demo.ResetItems();
            Require(grid.Count == 1000 && grid.PoolCount == 70, "1000 records use 70 pooled cells");
            int before = grid.BindCount;
            grid.ScrollToIndex(500);
            Require(grid.BindCount - before <= 70, "Large jump binds at most pool capacity");
            CheckVisible(grid, 501, 550);
            grid.ScrollToIndex(999);
            CheckVisible(grid, 951, 1000);
            grid.ScrollToIndex(0);
            CheckVisible(grid, 1, 50);
            InventoryDemoCell selectedCell = grid.GetComponentsInChildren<InventoryDemoCell>()[0];
            int selected = selectedCell.ItemId;
            selectedCell.Button.onClick.Invoke();
            grid.ScrollToIndex(999);
            grid.ScrollToIndex(0);
            Require(demo.Status.text.Contains("Selected ID: " + selected), "Selection survives recycling");
            grid.GetComponent<UnityEngine.UI.ScrollRect>().verticalNormalizedPosition = 0f;
            Canvas.ForceUpdateCanvases();
            grid.RefreshVisible(false);
            CheckVisible(grid, 951, 1000);
            demo.ToggleMode();
            Require(grid.Count == 50, "Paged mode binds only 50 records");
            demo.End();
            CheckVisible(grid, 951, 1000);
            demo.Reverse();
            CheckVisible(grid, 1, 50);
            demo.Empty();
            Require(grid.Count == 0 && ActiveCount(grid) == 0, "Empty data hides all cells");
            demo.ToggleMode();
            int[] counts = new[] { 1, 49, 50, 51, 997 };
            foreach (int count in counts)
            {
                grid.SetData(count, BindTestCell);
                grid.ScrollToIndex(count - 1);
                HashSet<int> ids = new HashSet<int>();
                foreach (InventoryDemoCell cell in grid.GetComponentsInChildren<InventoryDemoCell>())
                {
                    Require(cell.ItemId >= 1 && cell.ItemId <= count && ids.Add(cell.ItemId), "Partial rows have unique valid data");
                }
                Require(ids.Contains(count), "Last item visible for count " + count);
            }
            demo.ResetItems();
            for (int i = 0; i < 200; i++)
            {
                grid.ScrollToIndex(i * 347 % 1000);
            }
            Require(grid.PoolCount == 70, "Pool stays at 70 after 200 jumps");
            demo.ResetItems();
            return "PASS: pool=70; jumps/top/bottom/paging/reverse/empty/1,49,50,51,997 records/200 jumps.";
        }

        private static void BindTestCell(RectTransform rect, int index)
        {
            rect.GetComponent<InventoryDemoCell>().Bind(new InventoryDemoItem(index + 1), -1, null);
        }

        private static int ActiveCount(VirtualInventoryGrid grid)
        {
            return grid.GetComponentsInChildren<InventoryDemoCell>().Length;
        }

        private static void CheckVisible(VirtualInventoryGrid grid, int first, int last)
        {
            HashSet<int> ids = new HashSet<int>();
            foreach (InventoryDemoCell cell in grid.GetComponentsInChildren<InventoryDemoCell>())
            {
                Require(ids.Add(cell.ItemId), "No duplicate item IDs");
            }
            for (int id = first; id <= last; id++)
            {
                Require(ids.Contains(id), "Expected item " + id);
            }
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
