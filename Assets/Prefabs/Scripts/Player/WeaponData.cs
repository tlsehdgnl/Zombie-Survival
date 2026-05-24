using UnityEngine;

namespace ProjectCap.Weapons
{
    public enum WeaponAnimType { Pistol = 1, Rifle = 2 }

    [CreateAssetMenu(fileName = "NewWeaponData", menuName = "ProjectCap/WeaponData")]
    public class WeaponData : ScriptableObject
    {
        [Header("기본 정보")]
        public string weaponName;
        public GameObject weaponModelPrefab; // 추가: 캐릭터 손에 들려줄 무기 3D 모델
        public GameObject projectilePrefab;

        [Header("애니메이션")]
        public WeaponAnimType weaponAnimType = WeaponAnimType.Pistol;

        [Header("전투 스탯")]
        public float damage = 10f;
        public float attackRange = 10f;
        public float attackInterval = 1.0f;
        public float projectileSpeed = 15f;
        
        [Header("성장")]
        public int maxLevel = 5;
    }
}