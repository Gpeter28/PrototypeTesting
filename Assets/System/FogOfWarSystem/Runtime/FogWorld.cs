using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Peter28.System.FogOfWarSystem
{
    public sealed class FogWorld : MonoBehaviour
    {
        [Min(0.02f)] public float UpdateInterval = 0.1f;
        [Min(0.01f)] public float EdgeFeather = 1.5f;
        [Min(0.001f)] public float TransitionSeconds = 0.12f;
        public bool UseHeight;
        public bool DebugOverview;

        private readonly List<FogRevealer> revealers = new List<FogRevealer>();
        private readonly Stopwatch timer = new Stopwatch();
        private FogMask mask;
        private float elapsed;
        private static readonly int MaskId = Shader.PropertyToID("_PeterFogMask");
        private static readonly int BoundsId = Shader.PropertyToID("_PeterFogBounds");
        private static readonly int EnabledId = Shader.PropertyToID("_PeterFogEnabled");

        public FogGrid Grid { get; private set; }
        public float LastUpdateMilliseconds { get; private set; }
        public int VisibleCells { get; private set; }
        public int ExploredCells { get; private set; }

        public Texture2D MaskTexture
        {
            get
            {
                return mask == null ? null : mask.Texture;
            }
        }

        public void Initialize(FogGrid grid)
        {
            if (mask != null)
            {
                mask.Dispose();
            }

            Grid = grid;
            mask = new FogMask(grid);
            Shader.SetGlobalVector(BoundsId, new Vector4(grid.Origin.x, grid.Origin.y,
                1f / (grid.Width * grid.CellSize), 1f / (grid.Depth * grid.CellSize)));
            Shader.SetGlobalTexture(MaskId, mask.Texture);
            Tick(1f);
        }

        public void AddRevealer(FogRevealer revealer)
        {
            if (revealer != null && !revealers.Contains(revealer))
            {
                revealers.Add(revealer);
            }
        }

        public void RemoveRevealer(FogRevealer revealer)
        {
            revealers.Remove(revealer);
        }

        public void ResetExploration()
        {
            if (Grid == null)
            {
                return;
            }

            Grid.ClearExploration();
            mask.Reset();
            Tick(1f);
        }

        public void Tick(float deltaTime)
        {
            if (Grid == null)
            {
                return;
            }

            timer.Restart();
            // [FOW-9] 调用链：清空本轮 -> 合并所有观察者 -> FogMask 生成渐变纹理。
            // 网格逻辑在这里完成，之后的模糊不会反向改变 Visible/Explored。
            Grid.BeginVisibility();
            foreach (FogRevealer revealer in revealers)
            {
                if (revealer != null && revealer.isActiveAndEnabled)
                {
                    FogVisibility.Reveal(Grid, revealer.EyePosition, revealer.Radius, EdgeFeather, UseHeight);
                }
            }

            VisibleCells = 0;
            ExploredCells = 0;
            for (int i = 0; i < Grid.Visible.Length; i++)
            {
                if (Grid.Visible[i])
                {
                    VisibleCells++;
                }

                if (Grid.Explored[i])
                {
                    ExploredCells++;
                }
            }

            mask.Update(deltaTime, TransitionSeconds);
            timer.Stop();
            LastUpdateMilliseconds = (float)timer.Elapsed.TotalMilliseconds;
        }

        public bool IsTargetVisible(Vector3 target)
        {
            if (Grid == null)
            {
                return false;
            }

            foreach (FogRevealer revealer in revealers)
            {
                if (revealer == null || !revealer.isActiveAndEnabled)
                {
                    continue;
                }

                Vector3 eye = revealer.EyePosition;
                float distance = Vector2.Distance(new Vector2(eye.x, eye.z), new Vector2(target.x, target.z));
                if (distance <= revealer.Radius && FogLineOfSight.IsClear(Grid, eye, target, UseHeight))
                {
                    return true;
                }
            }

            return false;
        }

        private void Update()
        {
            Shader.SetGlobalFloat(EnabledId, DebugOverview ? 0f : 1f);
            elapsed += Time.deltaTime;
            if (elapsed >= UpdateInterval)
            {
                Tick(elapsed);
                elapsed = 0f;
            }
        }

        private void OnDisable()
        {
            Shader.SetGlobalFloat(EnabledId, 0f);
        }

        private void OnDestroy()
        {
            if (mask != null)
            {
                mask.Dispose();
            }
        }
    }
}
