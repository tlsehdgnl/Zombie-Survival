using UnityEngine;
using ProjectCap.Utils;

public class Bullet : MonoBehaviour
{
    public float speed = 100f;
    public float lifeTime = 3f;
    public float damage = 30f;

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
            Destroy(gameObject);
        }
        else if (isGround)
        {
            Destroy(gameObject);
        }
        // 그 외(예: 적의 투사체 등)는 통과함
    }
}