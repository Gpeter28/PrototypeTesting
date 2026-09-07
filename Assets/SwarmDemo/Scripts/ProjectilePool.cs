using System.Collections.Generic;
using UnityEngine;

namespace SwarmDemo
{
    // 只管理租借/归还，不计算攻击参数，也不决定分裂规则。
    public sealed class ProjectilePool
    {
        readonly Stack<Projectile> available = new Stack<Projectile>();
        readonly HashSet<Projectile> leased = new HashSet<Projectile>();
        readonly Transform root;
        public int ActiveCount
        {
            get
            {
                return leased.Count;
            }
        }

        public int TotalSpawned { get; private set; }

        public ProjectilePool(Transform parent)
        {
            root = parent;
        }

        internal Projectile Rent()
        {
            if (ActiveCount >= 700)
            {
                return null;
            }

            Projectile projectile;
            if (available.Count > 0)
            {
                projectile = available.Pop();
            }
            else
            {
                var go = new GameObject("Projectile");
                go.SetActive(false);
                go.transform.SetParent(root);
                projectile = go.AddComponent<Projectile>();
            }

            leased.Add(projectile);
            TotalSpawned++;
            return projectile;
        }

        internal void Return(Projectile projectile)
        {
            if (!leased.Remove(projectile))
            {
                return;
            }

            projectile.gameObject.SetActive(false);
            available.Push(projectile);
        }
    }
}
