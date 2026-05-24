/**
 * @file WeaponSystem.cs
 * @purpose 플레이어가 장착한 모든 무기의 공격 주기를 관리하는 메인 시스템입니다.
 * @responsibility
 * - 장착된 무기들의 개별 쿨타임 추적
 * - 타겟팅 시스템을 통해 최적의 공격 대상 선별
 * - 공격 시점에 맞춰 투사체 또는 공격 범위 생성 요청
 */

using UnityEngine;
using System.Collections.Generic;
using ProjectCap.Actors;
using ProjectCap.Core;

namespace ProjectCap.Weapons
{
    public class WeaponSystem : MonoBehaviour, IUpdatable
    {
        [System.Serializable]
        public class WeaponInstance
        {
            public WeaponData data;
            public float timer;

            public WeaponInstance(WeaponData data)
            {
                this.data = data;
                this.timer = 0f;
            }
        }

        [Header("장착된 무기")]
        [SerializeField] private List<WeaponData> initialWeapons;
        private List<WeaponInstance> _activeWeapons = new List<WeaponInstance>();
        
        [Header("무기 장착 설정")]
        [SerializeField] private Transform weaponHolder; // 인스펙터에서 캐릭터의 '오른손(WeaponHolder)'을 연결하세요.
        private GameObject _currentWeaponModel;

        private int _currentWeaponIndex = 0; // 현재 선택된 무기의 인덱스
        private bool _isWeaponHolstered = false; // 무기를 집어넣었는지 여부
        private Animator _animator;

        private void Start()
        {
            _animator = GetComponentInChildren<Animator>();

            if (initialWeapons == null || initialWeapons.Count == 0)
            {
                Debug.LogWarning("[WeaponSystem] 시작 무기(Initial Weapons) 리스트가 비어있습니다! 인스펙터에서 WeaponData를 추가해주세요.");
            }

            foreach (var data in initialWeapons)
            {
                _activeWeapons.Add(new WeaponInstance(data));
            }

            // 첫 번째 무기의 모델을 캐릭터 손에 생성하여 보여줍니다.
            if (_activeWeapons.Count > 0)
            {
                _currentWeaponIndex = 0;
                EquipWeaponVisual(_activeWeapons[0].data);
            }

            if (UpdateManager.Instance != null)
                UpdateManager.Instance.Register(this);
        }

        public void OnUpdate(float deltaTime)
        {
            HandleInput();

            for (int i = 0; i < _activeWeapons.Count; i++)
            {
                var weapon = _activeWeapons[i];
                
                if (weapon == null || weapon.data == null) continue; // 빈 무기 데이터 방어 코드

                weapon.timer += deltaTime;

                // 현재 들고 있는 무기만 공격 가능
                if (!_isWeaponHolstered && i == _currentWeaponIndex)
                {
                    if (weapon.timer >= weapon.data.attackInterval)
                    {
                        TryAttack(weapon);
                    }
                }
            }
        }

        private void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) SwitchWeapon(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) SwitchWeapon(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) SwitchWeapon(2);
            else if (Input.GetKeyDown(KeyCode.Alpha4)) SwitchWeapon(3);

            if (Input.GetKeyDown(KeyCode.F)) ToggleHolster();
        }

        private void SwitchWeapon(int index)
        {
            if (index < 0 || index >= _activeWeapons.Count) return; // 등록되지 않은 무기면 무시
            if (_currentWeaponIndex == index && !_isWeaponHolstered) return; // 이미 들고 있는 무기면 무시

            _currentWeaponIndex = index;
            _isWeaponHolstered = false;
            EquipWeaponVisual(_activeWeapons[_currentWeaponIndex].data);
        }

        private void ToggleHolster()
        {
            if (_activeWeapons.Count == 0) return;

            _isWeaponHolstered = !_isWeaponHolstered;

            if (_isWeaponHolstered)
            {
                if (_currentWeaponModel != null) Destroy(_currentWeaponModel);
                SetAnimatorBool("IsHolstered", true);
                SetAnimatorInt("WeaponType", 0); // 비무장 상태
            }
            else
            {
                EquipWeaponVisual(_activeWeapons[_currentWeaponIndex].data);
            }
        }

        // 무기 외형을 화면에 띄우는 함수
        private void EquipWeaponVisual(WeaponData data)
        {
            if (_currentWeaponModel != null) Destroy(_currentWeaponModel); // 기존 무기 제거

            if (data != null && data.weaponModelPrefab != null && weaponHolder != null)
            {
                _currentWeaponModel = Instantiate(data.weaponModelPrefab, weaponHolder);
                
                // 무기 모델 안에서 "FirePoint"라는 이름의 빈 오브젝트를 찾아 플레이어의 발사 위치로 자동 지정합니다.
                Transform fp = FindChildRecursive(_currentWeaponModel.transform, "FirePoint");
                
                if (PlayerController.Instance != null)
                {
                    PlayerController.Instance.firePoint = fp != null ? fp : _currentWeaponModel.transform;
                }

                // 무기 장착 시 무기 종류(권총/소총)를 애니메이터에 전달
                SetAnimatorInt("WeaponType", (int)data.weaponAnimType);
                SetAnimatorBool("IsHolstered", false);
            }
        }

        // 자식 오브젝트들을 모두 뒤져서 특정 이름의 오브젝트를 찾는 유틸리티 함수
        private Transform FindChildRecursive(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name) return child;
                Transform found = FindChildRecursive(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private void TryAttack(WeaponInstance weapon)
        {
            if (TargetingSystem.Instance == null)
            {
                Debug.LogError("[WeaponSystem] 에러! 씬에 'TargetingSystem'이 없습니다. 하이어라키 창에 빈 게임 오브젝트를 만들고 TargetingSystem 스크립트를 추가해주세요.");
                return;
            }

            Transform target = TargetingSystem.Instance.GetNearestEnemy(transform.position, weapon.data.attackRange);

            if (target != null)
            {
                FireProjectile(weapon, target);
                weapon.timer -= weapon.data.attackInterval; // 초과된 시간을 보존하여 정확한 공격 속도 유지
            }
        }

        private void FireProjectile(WeaponInstance weapon, Transform target)
        {
            GameObject projGo = PoolManager.Instance.Get(weapon.data.projectilePrefab);
            
            // 총알 생성 위치를 무기의 총구 위치(firePoint)로 설정합니다.
            Transform fp = PlayerController.Instance != null ? PlayerController.Instance.firePoint : weaponHolder;
            projGo.transform.position = fp != null ? fp.position : transform.position;

            Projectile projectile = projGo.GetComponent<Projectile>();
            if (projectile != null)
            {
                projectile.Init(weapon.data, target, weapon.data.projectilePrefab);
            }
        }

        private void SetAnimatorInt(string paramName, int value)
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            foreach (var param in _animator.parameters)
            {
                if (param.name == paramName)
                {
                    _animator.SetInteger(paramName, value);
                    return;
                }
            }
        }

        private void SetAnimatorBool(string paramName, bool value)
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            foreach (var param in _animator.parameters)
            {
                if (param.name == paramName)
                {
                    _animator.SetBool(paramName, value);
                    return;
                }
            }
        }
    }
}
