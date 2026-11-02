using System;
using UnityEngine;

namespace Peter28.System.FogOfWarSystem
{
    /// <summary>Visual-only separable binomial filtering. Never used for gameplay queries.</summary>
    public sealed class FogMask : IDisposable
    {
        private readonly FogGrid grid;
        private readonly Vector2[] horizontal;
        private readonly Color32[] pixels;
        private readonly float[] current;
        private readonly float[] explored;
        private readonly int[] weights =
        {
            1, 4, 6, 4, 1
        };

        public Texture2D Texture { get; }

        public FogMask(FogGrid source)
        {
            grid = source;
            horizontal = new Vector2[grid.Visible.Length];
            pixels = new Color32[grid.Visible.Length];
            current = new float[grid.Visible.Length];
            explored = new float[grid.Visible.Length];
            Texture = new Texture2D(grid.Width, grid.Depth, TextureFormat.RGBA32, false, true);
            Texture.name = "Fog visibility RG / hard visibility B";
            Texture.wrapMode = TextureWrapMode.Clamp;
            Texture.filterMode = FilterMode.Bilinear;
        }

        public void Update(float elapsed, float transitionSeconds)
        {
            for (int z = 0; z < grid.Depth; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    Vector2 sum = Vector2.zero;
                    for (int tap = -2; tap <= 2; tap++)
                    {
                        int sampleX = Mathf.Clamp(x + tap, 0, grid.Width - 1);
                        int index = sampleX + z * grid.Width;
                        sum += new Vector2(grid.Strength[index], grid.Explored[index] ? 1f : 0f) * weights[tap + 2];
                    }

                    horizontal[x + z * grid.Width] = sum / 16f;
                }
            }

            float amount = 1f - Mathf.Exp(-elapsed / Mathf.Max(0.001f, transitionSeconds));
            for (int z = 0; z < grid.Depth; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    Vector2 sum = Vector2.zero;
                    for (int tap = -2; tap <= 2; tap++)
                    {
                        int sampleZ = Mathf.Clamp(z + tap, 0, grid.Depth - 1);
                        sum += horizontal[x + sampleZ * grid.Width] * weights[tap + 2];
                    }

                    int index = x + z * grid.Width;
                    // Feather inward: filtering must not reveal the other side of a wall.
                    float visibleTarget = grid.Visible[index] ? Mathf.Min(sum.x / 16f, grid.Strength[index]) : 0f;
                    float exploredTarget = grid.Explored[index] ? sum.y / 16f : 0f;
                    current[index] = Mathf.Lerp(current[index], visibleTarget, amount);
                    explored[index] = Mathf.Lerp(explored[index], exploredTarget, amount);
                    pixels[index] = new Color32(ToByte(current[index]), ToByte(explored[index]),
                        grid.Visible[index] ? (byte)255 : (byte)0, 255);
                }
            }

            Texture.SetPixels32(pixels);
            Texture.Apply(false, false);
        }

        public void Reset()
        {
            Array.Clear(current, 0, current.Length);
            Array.Clear(explored, 0, explored.Length);
        }

        public void Dispose()
        {
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(Texture);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(Texture);
            }
        }

        private static byte ToByte(float value)
        {
            return (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
        }
    }
}
