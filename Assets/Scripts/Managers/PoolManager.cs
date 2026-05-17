/**
 * @file PoolManager.cs
 * @purpose 대규모 전투 최적화를 위해 Stack 기반의 O(1) 오브젝트 풀링을 제공합니다.
 * @responsibility
 * - 프리팹별 Stack을 관리하여 즉각적인 객체 대여/반납 수행
 * - InstanceID를 키값으로 사용하여 Dictionary 검색 속도 최적화
 * - 대규모 물량 상황에서도 프레임 드랍 없는 객체 관리
 */

using System.Collections.Generic;
using UnityEngine;

namespace ProjectCap.Core
{
    public class PoolManager : MonoBehaviour
    {
        public static PoolManager Instance { get; private set; }

        // 프리팹의 InstanceID를 키로 사용하는 Stack Dictionary
        private Dictionary<int, Stack<GameObject>> _pools = new Dictionary<int, Stack<GameObject>>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// 풀에서 객체를 가져오며 위치와 회전값을 즉시 설정합니다.
        /// </summary>
        public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;

            int id = prefab.GetInstanceID();

            if (!_pools.ContainsKey(id))
            {
                _pools.Add(id, new Stack<GameObject>());
            }

            GameObject select = null;

            if (_pools[id].Count > 0)
            {
                select = _pools[id].Pop();
                select.transform.position = position;
                select.transform.rotation = rotation;
            }
            else
            {
                // 핵심: 생성할 때부터 올바른 위치를 주어 NavMesh 에러를 방지합니다.
                select = Instantiate(prefab, position, rotation, transform);
            }

            select.SetActive(true);
            return select;
        }

        /// <summary>
        /// 기존 방식 호환을 위한 메서드
        /// </summary>
        public GameObject Get(GameObject prefab)
        {
            return Get(prefab, transform.position, transform.rotation);
        }

        /// <summary>
        /// 객체를 풀로 반납합니다. (O(1))
        /// </summary>
        /// <param name="prefab">원본 프리팹 (어떤 풀에 넣을지 결정)</param>
        /// <param name="instance">반납할 객체</param>
        public void Release(GameObject prefab, GameObject instance)
        {
            if (prefab == null || instance == null) return;

            int id = prefab.GetInstanceID();

            // 안전장치: 풀이 없으면 생성
            if (!_pools.ContainsKey(id))
            {
                _pools.Add(id, new Stack<GameObject>());
            }

            instance.SetActive(false);
            _pools[id].Push(instance);
        }
    }
}
