using UnityEngine;
using ProjectCap.Utils;
using ProjectCap.Actors;
using ProjectCap.Core;

/**
 * @file Bullet.cs
 * @purpose 플레이어의 원거리 공격 투사체 로직을 관리합니다.
 * @responsibility
 * - 고속 이동 및 레이캐스트 기반 정밀 충돌 판정 (터널링 방지)
 * - 관통 및 데미지 전달
 * - 오브젝트 풀링 반납 처리
 */
public class Bullet : MonoBehaviour
{
    public float speed = 100f;
    public float lifeTime = 3f;
    public float damage = 30f;

    [Header("확장 스탯")]
    public int remainingPierce = 0;
    public bool isCritical = false;

    private float _currentLifeTime;
    private Vector3 _lastPosition;
    private GameObject _originPrefab; // 풀 반납을 위한 원본 프리팹 참조

    // PoolManager에서 초기화할 때 호출해줄 함수
    public void Initialize(float dmg, bool crit, int pierce, GameObject prefab)
    {
        damage = dmg;
        isCritical = crit;
        remainingPierce = pierce;
        _originPrefab = prefab;
        _currentLifeTime = lifeTime;
        _lastPosition = transform.position;
    }

    private void OnEnable()
    {
        _currentLifeTime = lifeTime;
        _lastPosition = transform.position;
    }

    private void Update()
    {
        // 수명 체크
        _currentLifeTime -= Time.deltaTime;
        if (_currentLifeTime <= 0)
        {
            Release();
            return;
        }

        // 1. 이동 전 위치 기록
        _lastPosition = transform.position;

        // 2. 실제 이동
        transform.Translate(Vector3.forward * speed * Time.deltaTime);

        // 3. 고속 이동 터널링 방지를 위한 레이캐스트 검사 (궤적 검사)
        Vector3 moveDir = transform.position - _lastPosition;
        float moveDist = moveDir.magnitude;

        if (moveDist > 0)
        {
            // [개선] 단순 레이캐스트(선) 대신 SphereCast(반지름 0.2f의 원통)를 사용하여 판정 범위 확장
            if (Physics.SphereCast(_lastPosition, 0.2f, moveDir.normalized, out RaycastHit hit, moveDist + 0.1f))
            {
                // 충돌 처리 (OnTriggerEnter와 중복되지 않도록 여기서 처리 후 바로 종료)
                HandleCollision(hit.collider);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // 레이캐스트가 놓칠 수도 있는 근거리 충돌 대비용
        HandleCollision(other);
    }

    private void HandleCollision(Collider other)
    {
        if (!gameObject.activeSelf) return; // 이미 처리된 총알 무시
        if (other.CompareTag("Player")) return; // 자기 자신 무시

        // 1. 적(IDamageable)인지 확인
        IDamageable damageable = other.GetComponent<IDamageable>();

        // 2. 지형 레이어인지 확인
        int layer = other.gameObject.layer;
        bool isGround = layer == LayerMask.NameToLayer("Ground") || layer == LayerMask.NameToLayer("Default");

        if (damageable != null)
        {
            damageable.TakeDamage(damage, isCritical);

            // 관통 로직: 횟수가 남아있으면 파괴되지 않고 관통
            if (remainingPierce > 0)
            {
                remainingPierce--;
            }
            else
            {
                Release();
            }
        }
        else if (isGround && !other.isTrigger)
        {
            Release();
        }
    }

    private void Release()
    {
        if (!gameObject.activeSelf) return;

        if (PoolManager.Instance != null && _originPrefab != null)
        {
            PoolManager.Instance.Release(_originPrefab, gameObject);
        }
        else
        {
            // 풀매니저가 없거나 데이터가 없는 경우만 최후의 수단으로 비활성화
            gameObject.SetActive(false);
        }
    }
}
