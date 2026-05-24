/**
 * @file EnemyProjectile.cs
 * @purpose 원거리 적이 발사하는 투사체의 이동과 충돌을 관리합니다.
 * @responsibility
 * - IUpdatable을 통한 중앙 집중식 이동 업데이트
 * - 레이캐스트 기반 정밀 충돌 판정 (터널링 방지)
 * - 플레이어 충돌 시 데미지 전달 및 풀 반납
 * - 지형지물 충돌 시 즉시 소멸
 */

using UnityEngine;
using ProjectCap.Core;
using ProjectCap.Utils;

namespace ProjectCap.Actors.Enemy
{
    public class EnemyProjectile : MonoBehaviour, IUpdatable
    {
        [Header("Settings")]
        [SerializeField] private float _speed = 10f;
        [SerializeField] private float _damage = 10f;
        [SerializeField] private float _lifeTime = 5f;

        [Header("Visual Effects")]
        [SerializeField] private Color glowColor = Color.yellow;
        [SerializeField] private float glowIntensity = 2f;
        [SerializeField] private bool useTrail = true;
        [SerializeField] private Color trailColor = Color.yellow;
        [SerializeField] private float trailTime = 0.5f;
        [SerializeField] private float trailWidth = 0.1f;

        private float _elapsedTime;
        private Vector3 _direction;
        private GameObject _originPrefab;
        private bool _isReleased;
        private Vector3 _lastPosition;

        private MeshRenderer _renderer;
        private TrailRenderer _trail;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _trail = GetComponent<TrailRenderer>();
            
            if (_trail != null) _trail.enabled = false;
        }

        public void Initialize(Vector3 direction, float speed, float damage, float lifeTime, GameObject originPrefab)
        {
            _direction = direction.normalized;
            _speed = speed;
            _damage = damage;
            _lifeTime = lifeTime;
            _elapsedTime = 0f;
            _originPrefab = originPrefab;
            _isReleased = false;
            _lastPosition = transform.position;

            if (_direction != Vector3.zero)
            {
                transform.forward = _direction;
            }

            ApplyVisualEffects();

            if (UpdateManager.Instance != null)
            {
                UpdateManager.Instance.Register(this);
            }
        }

        private void ApplyVisualEffects()
        {
            if (_renderer != null)
            {
                Material mat = _renderer.material;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColor, glowColor * glowIntensity);
            }

            if (_trail != null)
            {
                _trail.enabled = useTrail;
                if (useTrail)
                {
                    _trail.emitting = true;
                    _trail.startColor = trailColor;
                    _trail.endColor = new Color(trailColor.r, trailColor.g, trailColor.b, 0);
                    _trail.time = trailTime;
                    _trail.widthMultiplier = trailWidth;
                    _trail.Clear();
                }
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

            // 1. 이동 전 위치 기록
            _lastPosition = transform.position;

            // 2. 이동
            transform.position += _direction * _speed * deltaTime;

            // 3. 터널링 방지를 위한 궤적 레이캐스트 검사
            float moveDist = Vector3.Distance(_lastPosition, transform.position);
            if (moveDist > 0)
            {
                // 모든 물리 레이어 체크 (플레이어, 지형, 벽 등)
                if (Physics.Raycast(_lastPosition, _direction, out RaycastHit hit, moveDist + 0.1f))
                {
                    HandleCollision(hit.collider);
                }
            }

            // 4. 수명 체크
            _elapsedTime += deltaTime;
            if (_elapsedTime >= _lifeTime)
            {
                Release();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // 레이캐스트가 놓칠 수 있는 아주 가까운 거리 충돌 대비
            HandleCollision(other);
        }

        private void HandleCollision(Collider other)
        {
            if (_isReleased) return;

            // 1. 플레이어인지 확인
            if (other.CompareTag("Player"))
            {
                if (ProjectCap.Actors.PlayerController.Instance != null)
                {
                    ProjectCap.Actors.PlayerController.Instance.TakeDamage(_damage);
                }
                Release();
            }
            // 2. 적 자신이나 다른 투사체 레이어는 무시
            else if (other.CompareTag("Enemy") || other.gameObject.layer == LayerMask.NameToLayer("Projectile"))
            {
                return;
            }
            // 3. 지형(벽, 바닥, 건물 등) 모든 물리 장애물에 부딪히면 소멸
            else if (!other.isTrigger)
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
