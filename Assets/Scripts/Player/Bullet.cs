using UnityEngine;
using ProjectCap.Utils;
using ProjectCap.Actors;

public class Bullet : MonoBehaviour
{
    public float speed = 100f;
    public float lifeTime = 3f;
    public float damage = 30f;

    [Header("확장 스탯")]
    public int remainingPierce = 0;
    public bool isCritical = false;

    private void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        // 1. 적(IDamageable)인지 확인
        IDamageable damageable = other.GetComponent<IDamageable>();

        // 2. 지형 레이어인지 확인
        int layer = other.gameObject.layer;
        bool isGround = layer == LayerMask.NameToLayer("Ground") || layer == LayerMask.NameToLayer("Default");

        if (damageable != null)
        {
            damageable.TakeDamage(damage);

            // 관통 로직: 횟수가 남아있으면 파괴되지 않고 관통
            if (remainingPierce > 0)
            {
                remainingPierce--;
                Debug.Log($"[Bullet] 적 관통! 남은 관통 횟수: {remainingPierce}");
            }
            else
            {
                Destroy(gameObject);
            }
        }
        else if (isGround)
        {
            Destroy(gameObject);
        }
    }
}