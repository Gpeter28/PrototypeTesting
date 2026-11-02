using System;
using UnityEditor;
using UnityEngine;

namespace Peter28.System.FogOfWarSystem
{
    public static class FogVerification
    {
        [MenuItem("Tools/Peter28/Fog of War/Verify Grid and Height Logic")]
        public static string Run()
        {
            int checks = 0;
            FogGrid grid = new FogGrid(12, 12, 1f, Vector2.zero);
            Vector3 eye = new Vector3(1.5f, 1.7f, 4.5f);
            Vector3 target = new Vector3(8.5f, 1.2f, 4.5f);
            Check(FogLineOfSight.IsClear(grid, eye, target, false), "Empty corridor", ref checks);
            Check(FogLineOfSight.IsClear(grid, new Vector3(4f, 1.7f, 2f),
                new Vector3(2f, 1.2f, 5f), false), "Negative direction endpoint on grid boundary", ref checks);
            Check(FogLineOfSight.IsClear(grid, new Vector3(2f, 1.2f, 5f),
                new Vector3(4f, 1.7f, 2f), false), "Boundary endpoint reversed", ref checks);
            SetWall(grid, 4, 4, 3f);
            Check(!FogLineOfSight.IsClear(grid, eye, target, false), "Wall blocks planar LOS", ref checks);
            Check(!FogLineOfSight.IsClear(grid, eye, target, true), "Tall wall blocks height LOS", ref checks);
            grid.OccluderTop[4 + 4 * grid.Width] = 0.7f;
            Check(FogLineOfSight.IsClear(grid, eye, target, true), "Low wall can be seen over", ref checks);
            Check(!FogLineOfSight.IsClear(grid, eye, target, false), "Low wall still blocks planar LOS", ref checks);
            Check(!FogLineOfSight.IsClear(grid, target, eye, false), "Planar LOS reverse direction", ref checks);
            Check(FogLineOfSight.IsClear(grid, target, eye, true), "Height LOS reverse direction", ref checks);

            grid = new FogGrid(12, 12, 1f, Vector2.zero);
            grid.Ground[4 + 4 * grid.Width] = 3.5f;
            Check(!FogLineOfSight.IsClear(grid, eye, target, true), "Ridge occludes valley", ref checks);
            Check(FogLineOfSight.IsClear(grid, eye, target, false), "Planar ignores terrain elevation", ref checks);
            Check(FogLineOfSight.IsClear(grid, eye + Vector3.up * 4f, target + Vector3.up * 4f, true),
                "Elevated eyes see over ridge", ref checks);

            grid = new FogGrid(8, 8, 1f, Vector2.zero);
            SetWall(grid, 2, 1, 4f);
            SetWall(grid, 1, 2, 4f);
            Check(!FogLineOfSight.IsClear(grid, new Vector3(1.5f, 1.7f, 1.5f),
                new Vector3(4.5f, 1.2f, 4.5f), false), "No diagonal corner leak", ref checks);
            Check(!FogLineOfSight.IsClear(grid, eye, new Vector3(-1f, 1f, 1f), true),
                "Outside map is hidden", ref checks);

            grid = new FogGrid(12, 12, 1f, Vector2.zero);
            SetWall(grid, 4, 4, 4f);
            FogVisibility.Reveal(grid, eye, 8f, 1.5f, false);
            Check(grid.Visible[4 + 4 * grid.Width], "First blocking wall is revealed", ref checks);
            Check(!grid.Visible[5 + 4 * grid.Width], "Behind blocking wall stays hidden", ref checks);
            Check(grid.Explored[2 + 4 * grid.Width], "Visible cell becomes explored", ref checks);
            grid.BeginVisibility();
            Check(!grid.Visible[2 + 4 * grid.Width] && grid.Explored[2 + 4 * grid.Width],
                "Current resets while memory persists", ref checks);
            FogVisibility.Reveal(grid, new Vector3(9.5f, 1.7f, 9.5f), 2f, 1f, false);
            FogVisibility.Reveal(grid, new Vector3(1.5f, 1.7f, 1.5f), 2f, 1f, false);
            Check(grid.Visible[9 + 9 * grid.Width] && grid.Visible[1 + grid.Width],
                "Multiple observers form a union", ref checks);
            grid.ClearExploration();
            Check(!grid.Explored[2 + 4 * grid.Width], "Exploration reset", ref checks);

            grid = new FogGrid(12, 12, 1f, Vector2.zero);
            FogVisibility.Reveal(grid, new Vector3(5.5f, 1.7f, 5.5f), 4f, 2f, false);
            using (FogMask mask = new FogMask(grid))
            {
                mask.Update(1f, 0.01f);
                Color[] pixels = mask.Texture.GetPixels();
                bool intermediate = false;
                bool hiddenStaysZero = true;
                for (int i = 0; i < pixels.Length; i++)
                {
                    intermediate |= pixels[i].r > 0.02f && pixels[i].r < 0.98f;
                    if (!grid.Visible[i] && pixels[i].r > 0.001f)
                    {
                        hiddenStaysZero = false;
                    }
                }

                Check(intermediate, "Mask has a gradient", ref checks);
                Check(hiddenStaysZero, "Blur does not brighten hidden texels", ref checks);
            }

            string result = "PASS: " + checks + " fog visibility, height, memory and gradient checks.";
            Debug.Log(result);
            return result;
        }

        private static void SetWall(FogGrid grid, int x, int z, float height)
        {
            int index = x + z * grid.Width;
            grid.Blocked[index] = true;
            grid.OccluderTop[index] = height;
        }

        private static void Check(bool condition, string description, ref int checks)
        {
            if (!condition)
            {
                throw new InvalidOperationException("Fog verification failed: " + description);
            }

            checks++;
        }
    }
}
