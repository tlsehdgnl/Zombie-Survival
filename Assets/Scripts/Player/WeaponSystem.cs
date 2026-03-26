/**
 * @file WeaponSystem.cs
 * @purpose 플레이어가 장착한 모든 무기의 공격 주기를 관리하는 메인 시스템입니다.
 * @responsibility
 * - 장착된 무기들의 개별 쿨타임 추적
 * - 타겟팅 시스템을 통해 최적의 공격 대상 선별
 * - 공격 시점에 맞춰 투사체 또는 공격 범위 생성 요청
 */

using UnityEngine;
using System.Collections.Generic;
using ProjectCap.Core;

namespace ProjectCap.Weapons
{
    public class WeaponSystem : MonoBehaviour, IUpdatable
    {
        [System.Serializable]
        public class WeaponInstance
        {
            public WeaponData data;
            public float timer;

            public WeaponInstance(WeaponData data)
            {
                this.data = data;
                this.timer = 0f;
            }
        }

        [Header("장착된 무기")]
        [SerializeField] private List<WeaponData> initialWeapons;
        private List<WeaponInstance> _activeWeapons = new List<WeaponInstance>();

        private void Start()
        {
            foreach (var data in initialWeapons)
            {
                _activeWeapons.Add(new WeaponInstance(data));
            }

            if (UpdateManager.Instance != null)
                UpdateManager.Instance.Register(this);
        }

        public void OnUpdate(float deltaTime)
        {
            foreach (var weapon in _activeWeapons)
            {
                weapon.timer += deltaTime;

                if (weapon.timer >= weapon.data.attackInterval)
                {
                    TryAttack(weapon);
                }
            }
        }

        private void TryAttack(WeaponInstance weapon)
        {
            Transform target = TargetingSystem.Instance.GetNearestEnemy(transform.position, weapon.data.attackRange);

            if (target != null)
            {
                FireProjectile(weapon, target);
                weapon.timer = 0f;
            }
        }

        private void FireProjectile(WeaponInstance weapon, Transform target)
        {
            GameObject projGo = PoolManager.Instance.Get(weapon.data.projectilePrefab);
            projGo.transform.position = transform.position;

            Projectile projectile = projGo.GetComponent<Projectile>();
            if (projectile != null)
            {
                projectile.Init(weapon.data, target, weapon.data.projectilePrefab);
            }
        }
    }
}
