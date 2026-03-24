/**
 * @file PoolManager.cs
 * @purpose 대규모 전투에서 발생하는 수천 개의 객체(적, 탄환)를 재사용하여 렉을 방지하는 시스템입니다.
 * @responsibility
 * - Instantiate/Destroy 대신 활성화/비활성화 방식으로 객체 관리
 * - 프리팹별 전용 풀 생성 및 관리
 * - 필요 시 동적 확장 기능 제공
 */

using System.Collections.Generic;
using UnityEngine;

namespace ProjectCap.Core
{
    public class PoolManager : MonoBehaviour
    {
        public static PoolManager Instance { get; private set; }

        private Dictionary<GameObject, List<GameObject>> _pools = new Dictionary<GameObject, List<GameObject>>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// 풀에서 객체를 가져오거나 새로 생성합니다.
        /// </summary>
        public GameObject Get(GameObject prefab)
        {
            if (!_pools.ContainsKey(prefab))
            {
                _pools.Add(prefab, new List<GameObject>());
            }

            GameObject select = null;

            // 1. 비활성화된 객체가 있는지 확인
            foreach (GameObject item in _pools[prefab])
            {
                if (item != null && !item.activeSelf)
                {
                    select = item;
                    select.SetActive(true);
                    break;
                }
            }

            // 2. 없으면 새로 생성
            if (select == null)
            {
                select = Instantiate(prefab, transform);
                _pools[prefab].Add(select);
            }

            return select;
        }
        
        /// <summary>
        /// 객체를 수동으로 반납할 때 사용합니다 (단순 SetActive(false)와 동일 효과)
        /// </summary>
        public void Release(GameObject go)
        {
            if (go != null)
            {
                go.SetActive(false);
            }
        }
    }
}
