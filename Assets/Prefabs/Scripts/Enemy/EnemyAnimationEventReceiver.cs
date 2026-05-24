using UnityEngine;
using ProjectCap.Actors.Enemy;

namespace ProjectCap.Actors.Enemy
{
    /**
     * @file EnemyAnimationEventReceiver.cs
     * @purpose 자식 오브젝트(모델)의 애니메이션 이벤트를 부모의 Enemy 스크립트로 전달합니다.
     * @responsibility
     * - Animator가 붙은 모델 오브젝트에서 발생하는 이벤트를 수신
     * - 부모 오브젝트의 RangedEnemy 또는 EnemyBase 클래스 함수 호출
     */
    public class EnemyAnimationEventReceiver : MonoBehaviour
    {
        private EnemyBase _enemyBase;

        private void Awake()
        {
            // 부모 오브젝트에서 EnemyBase(또는 상속받은 RangedEnemy)를 찾습니다.
            _enemyBase = GetComponentInParent<EnemyBase>();
        }

        /// <summary>
        /// 애니메이션 이벤트 'OnRangedAttack' 또는 'OnAttackEffect'를 수신하여 부모에게 전달합니다.
        /// </summary>
        public void OnRangedAttack()
        {
            if (_enemyBase is RangedEnemy ranged)
            {
                ranged.OnRangedAttack();
            }
            else if (_enemyBase != null)
            {
                // 원거리 적이 아니더라도 일반 공격 로직을 실행할 수 있게 합니다.
                _enemyBase.SendMessage("OnAttackEffect", SendMessageOptions.DontRequireReceiver);
            }
        }

        public void OnMeleeAttack()
        {
            if (_enemyBase != null)
            {
                _enemyBase.ApplyMeleeDamage();
            }
        }

        public void OnAttackEffect()
        {
            OnRangedAttack();
        }

        // 나중에 탱커나 다른 적의 이벤트(예: 발소리, 특수 공격 등)도 여기에 추가할 수 있습니다.
    }
}
