/**
 * @file ExplodingEnemy.cs
 * @purpose 플레이어 근처에서 자폭하여 범위 피해를 입히는 적 유닛입니다.
 * @responsibility
 * - 특정 거리 도달 시 자폭 시퀀스 시작 (이동 멈춤, 색상 변경)
 * - 일정 시간 후 폭발 및 주변 IDamageable 객체에 피해 전달
 * - 자폭 후 PoolManager를 통한 즉시 반납
 */

using System.Collections;
using UnityEngine;
using ProjectCap.Core;
using ProjectCap.Actors;
using ProjectCap.Utils;

namespace ProjectCap.Actors.Enemy
{
    public class ExplodingEnemy : EnemyBase
    {
        [Header("자폭 설정")]
        [SerializeField] private float explosionRadius = 3.0f;
        [SerializeField] private float detonationDelay = 1.5f;
        [SerializeField] private Color flashColor = Color.red;

        private bool _isExploding = false;
        private MeshRenderer[] _renderers;
        private Color[] _originalColors;

        protected override void Awake()
        {
            base.Awake();
            _renderers = GetComponentsInChildren<MeshRenderer>();
            _originalColors = new Color[_renderers.Length];
            
            // 최초 실행 시 원본 색상 저장
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null && _renderers[i].material.HasProperty("_Color"))
                {
                    _originalColors[i] = _renderers[i].material.color;
                }
                else
                {
                    _originalColors[i] = Color.white;
                }
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _isExploding = false;
            ResetVisuals();
        }

        public override void OnUpdate(float deltaTime)
        {
            if (_isExploding) return; // 자폭 중에는 기본 AI(이동/공격체크) 중지

            base.OnUpdate(deltaTime);
        }

        protected override void Attack()
        {
            // 기본 공격 대신 자폭 시퀀스 시작
            if (!_isExploding)
            {
                StartCoroutine(ExplosionSequence());
            }
        }

        private IEnumerator ExplosionSequence()
        {
            _isExploding = true;
            
            // 1. 이동 멈춤 (속도를 0으로 초기화)
            if (movement != null) movement.Initialize(0);

            // 2. 빨갛게 깜빡이는 연출
            float elapsed = 0f;
            bool isColorOn = false;

            while (elapsed < detonationDelay)
            {
                isColorOn = !isColorOn;
                SetColor(isColorOn ? flashColor : _originalColors[0]);
                
                // 시간이 지날수록 더 빨리 깜빡임
                float interval = Mathf.Lerp(0.3f, 0.05f, elapsed / detonationDelay);
                yield return new WaitForSeconds(interval);
                elapsed += interval;
            }

            // 3. 실제 폭발 처리
            Explode();
        }

        private void Explode()
        {
            // 주변 범위 데미지 (Physics.OverlapSphere 사용)
            Collider[] colliders = Physics.OverlapSphere(transform.position, explosionRadius);
            foreach (var col in colliders)
            {
                if (col.CompareTag("Player"))
                {
                    TestPlayerMovement.Instance.TakeDamage(enemyData.attackDamage);
                }
            }

            // 4. 사망 처리 (경험치 보석 생성 및 풀 반납)
            OnDeath();
        }

        private void SetColor(Color color)
        {
            if (_renderers == null) return;
            foreach (var r in _renderers)
            {
                if (r != null) r.material.color = color;
            }
        }

        private void ResetVisuals()
        {
            if (_renderers == null || _originalColors == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null) _renderers[i].material.color = _originalColors[i];
            }
        }
    }
}
