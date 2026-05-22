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

        private MeshRenderer _renderer;
        private TrailRenderer _trail;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _trail = GetComponent<TrailRenderer>();
            
            // 프리팹에서 TrailRenderer가 꺼져있을 수 있으므로 체크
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

            // 방향을 바라보도록 회전 설정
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
            // 발광 효과 적용
            if (_renderer != null)
            {
                Material mat = _renderer.material;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColor, glowColor * glowIntensity);
            }

            // 트레일 효과 적용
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
                    _trail.Clear(); // 잔상 초기화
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

            // 1. 플레이어인지 확인
            if (other.CompareTag("Player"))
            {
                if (PlayerController.Instance != null)
                {
                    PlayerController.Instance.TakeDamage(_damage);
                }
                Release();
            }
            // 2. 지형(바닥/벽)인지 확인
            else
            {
                int layer = other.gameObject.layer;
                bool isObstacle = layer == LayerMask.NameToLayer("Ground") || layer == LayerMask.NameToLayer("Default");
                
                // 주의: 충돌한 물체가 총알(보통 Projectile 레이어)이면 무시해야 함
                bool isBullet = layer == LayerMask.NameToLayer("Projectile");

                if (isObstacle && !isBullet)
                {
                    Release();
                }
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
