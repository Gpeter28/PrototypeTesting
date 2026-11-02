using System.Collections.Generic;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    // 只管理租借/归还，不计算攻击参数，也不决定分裂规则。
    public sealed class ProjectilePool
    {
        readonly Stack<Projectile> available = new Stack<Projectile>();
        readonly HashSet<Projectile> leased = new HashSet<Projectile>();
        readonly Transform root;
        readonly Projectile prefab;
        public int ActiveCount
        {
            get
            {
                return leased.Count;
            }
        }

        public int TotalSpawned { get; private set; }

        public ProjectilePool(Transform parent, Projectile prefab)
        {
            root = parent;
            this.prefab = prefab;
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
                projectile = Object.Instantiate(prefab, root);
                projectile.gameObject.SetActive(false);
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
