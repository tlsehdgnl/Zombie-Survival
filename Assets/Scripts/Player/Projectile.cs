using UnityEngine;
using ProjectCap.Core;
using ProjectCap.Utils;
using ProjectCap.Actors;

namespace ProjectCap.Weapons
{
    public class Projectile : MonoBehaviour, IUpdatable
    {
        private WeaponData _data;
        private Transform _target;
        private GameObject _originPrefab;
        private Vector3 _lastDirection;

        public void Init(WeaponData data, Transform target, GameObject originPrefab)
        {
            _data = data;
            _target = target;
            _originPrefab = originPrefab;
            _lastDirection = (target.position - transform.position).normalized;
            
            UpdateManager.Instance.Register(this);
        }

        public void OnUpdate(float deltaTime)
        {
            // 타겟이 사라져도 마지막 방향으로 진행
            Vector3 moveDir = _target != null ? (_target.position - transform.position).normalized : _lastDirection;
            _lastDirection = moveDir;

            transform.position += moveDir * _data.projectileSpeed * deltaTime;
            transform.forward = moveDir;

            // 화면 밖이나 일정 거리 이상 가면 회수 (단순화된 거리 기반 회수)
            if (Vector3.Distance(transform.position, PlayerController.Instance.transform.position) > _data.attackRange * 1.5f)
            {
                Release();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out IDamageable damageable))
            {
                damageable.TakeDamage(_data.damage);
                Release();
            }
            else
            {
                // 플레이어나 다른 투사체, 혹은 트리거가 아닌 경우에만 회수 (지형이나 벽 충돌 처리)
                if (!other.CompareTag("Player") && !other.CompareTag("Projectile") && !other.isTrigger)
                {
                    Release();
                }
            }
        }

        private void Release()
        {
            if (UpdateManager.Instance != null)
                UpdateManager.Instance.Unregister(this);
            PoolManager.Instance.Release(_originPrefab, gameObject);
        }
    }
}