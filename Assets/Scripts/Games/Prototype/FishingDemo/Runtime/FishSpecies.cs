using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    [CreateAssetMenu(menuName = "Peter28/Fishing/Fish Species")]
    public sealed class FishSpecies : ScriptableObject
    {
        public string DisplayName = "银鳞鱼";
        public int Value = 8;
        public float BiteEnergy = 7f;
        public float CatchSeconds = 1.1f;
        public float SwimSpeed = 0.8f;
        public float MinimumDepth = 0.5f;
        public float MaximumDepth = 6f;
        public float Size = 1f;
        public Color Tint = Color.white;
        public Sprite Sprite;
        public Material Material;
    }
}
