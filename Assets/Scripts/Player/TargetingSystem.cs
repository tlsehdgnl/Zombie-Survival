/**
 * @file TargetingSystem.cs
 * @purpose 대규모 적들 사이에서 무기가 공격할 대상을 가장 효율적으로 찾는 알고리즘을 담고 있습니다.
 * @responsibility
 * - 특정 반경 내에서 가장 가까운 적 선별
 * - 성능 최적화를 위한 공간 분할 또는 그리드 검색 활용 예정
 */

using UnityEngine;

namespace ProjectCap.Weapons
{
    public class TargetingSystem : MonoBehaviour
    {
        public static TargetingSystem Instance { get; private set; }

        [Header("설정")]
        [SerializeField] private LayerMask enemyLayer;
        [SerializeField] private int maxDetectionCount = 20;

        private Collider[] _results;

        private void Awake()
        {
            Instance = this;
            _results = new Collider[maxDetectionCount];
        }

        /// <summary>
        /// 특정 위치에서 가장 가까운 적의 Transform을 반환합니다.
        /// </summary>
        public Transform GetNearestEnemy(Vector3 center, float radius)
        {
            int count = Physics.OverlapSphereNonAlloc(center, radius, _results, enemyLayer);
            
            if (count == 0) return null;

            Transform nearest = null;
            float minDistance = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                float distance = Vector3.SqrMagnitude(_results[i].transform.position - center);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    nearest = _results[i].transform;
                }
            }

            return nearest;
        }
    }
}
