/**
 * @file UpdateManager.cs
 * @purpose 수많은 객체가 각각 Update()를 호출할 때 발생하는 오버헤드를 줄이기 위한 중앙 집중식 업데이트 시스템입니다.
 * @responsibility
 * - IUpdatable 인터페이스를 구현한 객체들을 리스트로 관리
 * - 단 하나의 Update() 루프에서 모든 등록된 객체의 업데이트 메서드 일괄 호출
 */

using System.Collections.Generic;
using UnityEngine;

namespace ProjectCap.Core
{
    /// <summary>
    /// UpdateManager에 등록되어 매 프레임 업데이트를 받을 객체 인터페이스
    /// </summary>
    public interface IUpdatable
    {
        void OnUpdate(float deltaTime);
    }

    public class UpdateManager : MonoBehaviour
    {
        public static UpdateManager Instance { get; private set; }

        private readonly List<IUpdatable> _updatables = new List<IUpdatable>(1000);
        private readonly List<IUpdatable> _toAdd = new List<IUpdatable>();
        private readonly List<IUpdatable> _toRemove = new List<IUpdatable>();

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

        public void Register(IUpdatable updatable)
        {
            if (!_updatables.Contains(updatable) && !_toAdd.Contains(updatable))
            {
                _toAdd.Add(updatable);
            }
        }

        public void Unregister(IUpdatable updatable)
        {
            if (_updatables.Contains(updatable) || _toAdd.Contains(updatable))
            {
                _toRemove.Add(updatable);
            }
        }

        private void Update()
        {
            // 신규 등록 처리
            if (_toAdd.Count > 0)
            {
                _updatables.AddRange(_toAdd);
                _toAdd.Clear();
            }

            // 제거 처리
            if (_toRemove.Count > 0)
            {
                foreach (var updatable in _toRemove)
                {
                    _updatables.Remove(updatable);
                }
                _toRemove.Clear();
            }

            // 전체 업데이트 실행
            float deltaTime = Time.deltaTime;
            for (int i = 0; i < _updatables.Count; i++)
            {
                _updatables[i].OnUpdate(deltaTime);
            }
        }
    }
}

