/**
 * @file Boss.cs
 * @purpose 하늘에서 떨어지며 등장하는 연출 및 전략적 공격 패턴
 */

using UnityEngine;
using System.Collections;
using ProjectCap.Actors;
using ProjectCap.UI;
using UnityEngine.SceneManagement;

namespace ProjectCap.Actors.Enemy
{
    public class Boss : EnemyBase
    {
        [Header("Intro Settings")]
        [SerializeField] private float dropHeight = 20.0f; // 얼마나 높은 곳에서 떨어질지
        [SerializeField] private float introIdleDuration = 2.0f; // 포효 전 대기 시간 (Intro_Idle 상태 유지)
        [SerializeField] private float roarDuration = 2.5f;
        [SerializeField] private float dropDuration = 1.0f; // 추락 시간 (원래 속도로 원복)
        [SerializeField] private float groundOffset = 3.0f; // EnemyMovement의 _yOffset(3.0)과 일치시킴
        [Header("Combat Settings")]
        [SerializeField] private float leapRangeMin = 10.0f;
        [SerializeField] private float leapRangeMax = 25.0f;
        [SerializeField] private float leapDuration = 0.8f; // 도약에 걸리는 시간
        [SerializeField] private float leapHeight = 5.0f; // 도약할 때의 최대 높이 (포물선)
        [SerializeField] private float leapCooldown = 10.0f; // 점프 공격 전용 쿨타임
        [Header("VFX Settings")]
        [SerializeField] private GameObject landingEffectPrefab; // 착지 시 생성할 이펙트 프리팹 (먼지 등)
        [SerializeField] private AudioClip roarSound; // [추가] 보스 포효 사운드
        private AudioSource _audioSource; 

        private bool _isIntroPlaying = true;
        private bool _isLeaping = false;
        private float _lastLeapTime = -100f; // 초기화 (처음에는 바로 쓸 수 있게)

        protected override void Awake()
        {
            base.Awake();
            
            // 오디오 소스 설정
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
            
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 1.0f; // 기본은 3D 사운드
        }

        public override void Initialize(float healthMultiplier = 1, float speedMultiplier = 1, float expMultiplier = 1, float damageMultiplier = 1)
        {
            base.Initialize(healthMultiplier, speedMultiplier, expMultiplier, damageMultiplier);
            
            // [UI 연출 시작] 보스 체력바 표시
            if (BossUIController.Instance != null && health != null && enemyData != null)
            {
                BossUIController.Instance.Show(health, enemyData.enemyName);
            }

            // 낙하 연출은 생략하고, 포효 시퀀스 코루틴 시작
            StartCoroutine(BossSkyDropSequence());
        }

        private IEnumerator BossSkyDropSequence()
        {
            _isIntroPlaying = true;

            // [추가] 보스 등장 시 플레이어 조작 잠금
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.SetInputLock(true);
            }

            // 1. 소환된 위치에서 지면 높이 최종 보정
            Vector3 spawnedPos = transform.position;
            float groundY = spawnedPos.y;
            if (Physics.Raycast(spawnedPos + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 20f))
            {
                groundY = hit.point.y;
            }
            transform.position = new Vector3(spawnedPos.x, groundY + groundOffset, spawnedPos.z);

            // 2. 즉시 플레이어를 바라보게 함
            if (PlayerController.Instance != null)
            {
                Vector3 lookDir = PlayerController.Instance.transform.position - transform.position;
                lookDir.y = 0; 
                if (lookDir != Vector3.zero)
                {
                    transform.rotation = Quaternion.LookRotation(lookDir);
                }
            }

            // 3. 포효 전 대기 (Intro_Idle 상태 유지)
            yield return new WaitForSeconds(introIdleDuration);

            // 4. 포효 애니메이션 실행
            if (animator != null)
            {
                animator.SetTrigger("Roar");
                
                // [개선] 2D 사운드로 재생하여 거리와 상관없이 크게 들리도록 설정
                if (_audioSource != null && roarSound != null)
                {
                    _audioSource.spatialBlend = 0f; // 2D 사운드 (전체 출력)
                    _audioSource.PlayOneShot(roarSound, 1.5f); // 볼륨 1.5배
                }

                Debug.Log($"[Boss] 등장! 포효를 시작합니다.");
            }

            // 5. 포효 시간 동안 대기 (이 시간 동안 플레이어 조작은 여전히 잠금 상태)
            yield return new WaitForSeconds(roarDuration);

            // 포효 종료 후 오디오 소스를 다시 3D로 복구
            if (_audioSource != null) _audioSource.spatialBlend = 1.0f;

            // [수정] 포효가 완전히 끝난 시점에 플레이어 조작 잠금 해제
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.SetInputLock(false);
            }

            _isIntroPlaying = false;

            // 5. 모든 연출 종료 후 NavMeshAgent 활성화 및 추격 시작
            UnityEngine.AI.NavMeshAgent agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null)
            {
                agent.enabled = true;
                agent.Warp(transform.position); 
            }
        }

        public override void OnUpdate(float deltaTime)
        {
            if (_isIntroPlaying || _isLeaping) return;
            base.OnUpdate(deltaTime);
        }

        protected override void UpdateChasing(float deltaTime)
        {
            if (_isIntroPlaying || _isLeaping) return;

            if (PlayerController.Instance == null) return;

            float distance = Vector3.Distance(transform.position, PlayerController.Instance.transform.position);

            // 점프 공격 조건: 체력 50% 이하 + 거리 10m~25m 사이 + 공격 쿨타임 완료 + 점프 전용 쿨타임 완료
            if (health != null && health.HealthRatio <= 0.5f && 
                distance >= leapRangeMin && distance <= leapRangeMax && 
                Time.time >= _lastAttackTime + enemyData.attackCooldown &&
                Time.time >= _lastLeapTime + leapCooldown)
            {
                StartCoroutine(JumpLeapSequence());
                return;
            }

            base.UpdateChasing(deltaTime);
        }

        private IEnumerator JumpLeapSequence()
        {
            if (PlayerController.Instance == null || animator == null) yield break;

            _isLeaping = true;
            _lastLeapTime = Time.time; // 점프 공격 전용 쿨타임 기록
            _lastAttackTime = Time.time;

            // 1. 도약 방향 설정 및 애니메이션 트리거
            Vector3 targetPos = PlayerController.Instance.transform.position;
            Vector3 startPos = transform.position;
            
            // 플레이어를 바라보게 회전
            Vector3 lookDir = targetPos - startPos;
            lookDir.y = 0;
            if (lookDir != Vector3.zero) transform.rotation = Quaternion.LookRotation(lookDir);

            animator.SetTrigger("Attack_Jump");
            
            // 2. 애니메이션 상 점프 시작 시점(0.14초)까지 대기
            yield return new WaitForSeconds(0.14f);

            // 3. 실제 도약 이동 (0.14초 ~ 1.25초 사이 이동, 약 1.11초 지속)
            float moveDuration = 1.11f; 
            float elapsed = 0f;
            
            // 도약 시작 시점의 플레이어 위치를 고정 (중간에 추적하지 않으므로 피할 수 있음)
            Vector3 playerPosAtLeap = PlayerController.Instance.transform.position;
            
            // 플레이어와 완전히 겹치지 않도록 앞쪽에 착지 목표 설정 (보스 덩치를 고려해 약 4m 앞)
            Vector3 dirToPlayer = playerPosAtLeap - startPos;
            dirToPlayer.y = 0;
            float distanceToPlayer = dirToPlayer.magnitude;
            dirToPlayer.Normalize();

            float stopOffset = 4.0f; // 겹침 방지 거리
            Vector3 leapTarget = startPos;
            if (distanceToPlayer > stopOffset)
            {
                leapTarget = playerPosAtLeap - (dirToPlayer * stopOffset);
            }
            else
            {
                leapTarget = playerPosAtLeap; // 거리가 너무 짧으면 그냥 해당 위치로
            }

            while (elapsed < moveDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / moveDuration;
                
                // 가속도가 붙는 커브 느낌
                float moveT = Mathf.SmoothStep(0, 1, t);
                
                Vector3 currentPos = Vector3.Lerp(startPos, leapTarget, moveT);
                
                // 포물선 높이 계산 (Sin 함수 사용: 0 -> 1 -> 0)
                float arcHeight = Mathf.Sin(t * Mathf.PI) * leapHeight;
                
                // 지면 높이 보정 유지 + 포물선 높이 추가
                if (Physics.Raycast(currentPos + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 10f, LayerMask.GetMask("Default", "Ground")))
                {
                    currentPos.y = hit.point.y + groundOffset + arcHeight;
                }
                else
                {
                    currentPos.y += arcHeight;
                }

                transform.position = currentPos;
                yield return null;
            }

            // 4. 착지 시점 연출 (이펙트 생성 및 데미지 처리)
            if (landingEffectPrefab != null)
            {
                // [수정] 생성 위치를 발바닥에서 1.5f 위로 올림 (사용자 요청 반영)
                Vector3 spawnPos = transform.position - new Vector3(0, groundOffset - 1.5f, 0);
                GameObject effect = Instantiate(landingEffectPrefab, spawnPos, Quaternion.identity);
                // 이펙트가 너무 오래 남지 않도록 5초 후 삭제 (사용자 요청 반영)
                Destroy(effect, 5.0f);
            }

            if (PlayerController.Instance != null && Vector3.Distance(transform.position, PlayerController.Instance.transform.position) <= 12.0f)
            {
                // [수정] 보스의 도약 공격은 쉴드를 5씩 차감
                PlayerController.Instance.TakeDamage(enemyData.attackDamage * currentDamageMultiplier, false, 5.0f);
            }

            // 5. 전체 애니메이션 시간 마무리 및 추가 대기 시간 (총 2.0초 동안 숨 고르기)
            yield return new WaitForSeconds(2.0f);

            // 6. 모든 동작이 완전히 끝난 시점에 쿨타임을 갱신하여 즉각적인 다음 공격 방지
            _lastAttackTime = Time.time;

            _isLeaping = false;
        }

        public override void ApplyMeleeDamage()
        {
            if (PlayerController.Instance == null || currentState == EnemyState.Dead) return;

            // 보스의 공격 범위는 일반 적보다 넓게 설정 (약 12m)
            float dist = Vector3.Distance(transform.position, PlayerController.Instance.transform.position);
            if (dist <= 12.0f) 
            {
                // [수정] 보스의 모든 공격은 쉴드를 5씩 차감
                PlayerController.Instance.TakeDamage(enemyData.attackDamage * currentDamageMultiplier, false, 5.0f);
                Debug.Log($"[Boss] 공격 성공! 쉴드 5 차감 판정 실행.");
            }
        }

        protected override void Attack()
        {
            if (PlayerController.Instance == null || animator == null) return;

            // 이미 도약 중이면 중복 실행 방지
            if (_isLeaping) return;

            // 근접 상태에서의 공격 패턴 트리거
            if (Random.value < 0.3f) animator.SetTrigger("Attack_Charge");
            else animator.SetTrigger("Attack_Quick");
            
            // 실제 데미지는 애니메이션 이벤트 OnMeleeAttack -> ApplyMeleeDamage()에서 처리됨
        }

        public override void OnDeath()
        {
            if (animator != null) animator.SetTrigger("Die");

            // [UI 연출 종료] 보스 체력바 숨기기
            if (BossUIController.Instance != null)
            {
                BossUIController.Instance.Hide();
            }

            // 마우스 커서 다시 보이게
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // 게임 클리어 씬 이동
            SceneManager.LoadScene("ClearScene");

            base.OnDeath();
        }
    }
}