using UnityEngine;

namespace Peter28.System.DungeonPrototype
{
    public sealed class DungeonSettings : ScriptableObject
    {
        [Range(4, 20)] public int RoomCount = 6;
        [Min(8f)] public float RoomSize = 12f;
        [Range(1, 10)] public int EnemiesPerRoom = 3;
        public bool RandomSeed = true;
        public int Seed = 48271;
        public bool RandomSpawnPositions = true;
        public Vector2[] SpawnPoints =
        {
            new Vector2(-3f, -2f),
            new Vector2(3f, -2f),
            new Vector2(-3f, 2f),
            new Vector2(3f, 2f),
            new Vector2(0f, 3f)
        };
    }
}
