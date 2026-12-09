using System;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class CitadelMapMotion : IDisposable
    {
        private static readonly int ClothTime = Shader.PropertyToID("_ClothTime");
        private static readonly int Interior = Shader.PropertyToID("_Interior");
        private readonly SpriteRenderer map;
        private readonly Material original;
        private readonly Material cloth;

        public CitadelMapMotion(SpriteRenderer renderer, bool interior)
        {
            map = renderer;
            var shader = Resources.Load<Shader>("StonewatchCloth/PaintedCloth");
            if (!map || !shader || !shader.isSupported)
            {
                return;
            }

            original = map.sharedMaterial;
            cloth = new Material(shader)
            {
                name = interior ? "Market cloth" : "Gate standards",
                hideFlags = HideFlags.DontSave
            };
            cloth.SetFloat(Interior, interior ? 1f : 0f);
            map.sharedMaterial = cloth;
        }

        public void SetTime(float seconds)
        {
            if (cloth)
            {
                cloth.SetFloat(ClothTime, seconds);
            }
        }

        public void Dispose()
        {
            if (map && map.sharedMaterial == cloth)
            {
                map.sharedMaterial = original;
            }
            if (cloth)
            {
                UnityEngine.Object.Destroy(cloth);
            }
        }
    }
}
