/**
 * @file EnemyProjectile.cs
 * @purpose 원거리 적이 발사하는 투사체의 이동과 충돌을 관리합니다.
 * @responsibility
 * - IUpdatable을 통한 중앙 집중식 이동 업데이트
 * - 플레이어 충돌 시 데미지 전달 및 풀 반납
 * - 일정 시간 경과 후 자동 풀 반납
 */

using UnityEngine;
using ProjectCap.Core;
using ProjectCap.Utils;

namespace ProjectCap.Actors.Enemy
{
    public class EnemyProjectile : MonoBehaviour, IUpdatable
    {
        private float _speed;
        private float _damage;
        private float _lifeTime;
        private float _elapsedTime;
        private Vector3 _direction;
        private GameObject _originPrefab;
        private bool _isReleased;

        public void Initialize(Vector3 direction, float speed, float damage, float lifeTime, GameObject originPrefab)
        {
            _direction = direction.normalized;
            _speed = speed;
            _damage = damage;
            _lifeTime = lifeTime;
            _elapsedTime = 0f;
            _originPrefab = originPrefab;
            _isReleased = false;

            // 방향을 바라보도록 회전 설정
            if (_direction != Vector3.zero)
            {
                transform.forward = _direction;
            }

            if (UpdateManager.Instance != null)
            {
                UpdateManager.Instance.Register(this);
            }
        }

        private void OnDisable()
        {
            if (UpdateManager.Instance != null)
            {
                UpdateManager.Instance.Unregister(this);
            }
        }

        public void OnUpdate(float deltaTime)
        {
            if (_isReleased) return;

            // 1. 이동
            transform.position += _direction * _speed * deltaTime;

            // 2. 수명 체크
            _elapsedTime += deltaTime;
            if (_elapsedTime >= _lifeTime)
            {
                Release();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isReleased) return;

            // 플레이어 태그 확인 (TestPlayerMovement가 있는 객체)
            if (other.CompareTag("Player"))
            {
                // 플레이어에게 데미지 전달 (임시로 TestPlayerMovement.Instance 사용, 추후 IDamageable 인터페이스로 개선 가능)
                if (TestPlayerMovement.Instance != null)
                {
                    TestPlayerMovement.Instance.TakeDamage(_damage);
                }
                Release();
            }
            // 장애물 충돌 시에도 제거 (추후 필요 시 레이어 추가)
            else if (other.gameObject.layer == LayerMask.NameToLayer("Ground") || other.CompareTag("Obstacle"))
            {
                Release();
            }
        }

        private void Release()
        {
            if (_isReleased) return;
            _isReleased = true;

            if (PoolManager.Instance != null && _originPrefab != null)
            {
                PoolManager.Instance.Release(_originPrefab, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
