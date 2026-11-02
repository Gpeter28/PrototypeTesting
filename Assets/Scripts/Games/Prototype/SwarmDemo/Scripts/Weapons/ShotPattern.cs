using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    // 发射角度与出生后的运动轨迹是两个独立概念。
    public static class ShotPattern
    {
        public static Vector2 Rotate(Vector2 direction, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector2(direction.x * Mathf.Cos(r) - direction.y * Mathf.Sin(r), direction.x * Mathf.Sin(r) + direction.y * Mathf.Cos(r));
        }

        public static float Angle(int index, int count, float spread)
        {
            return count <= 1 ? 0 : -spread * .5f + spread * index / (count - 1);
        }
    }
}
