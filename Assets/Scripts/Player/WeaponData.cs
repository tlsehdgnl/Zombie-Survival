using UnityEngine;

namespace ProjectCap.Weapons
{
    [CreateAssetMenu(fileName = "NewWeaponData", menuName = "ProjectCap/WeaponData")]
    public class WeaponData : ScriptableObject
    {
        [Header("기본 정보")]
        public string weaponName;
        public GameObject projectilePrefab;

        [Header("전투 스탯")]
        public float damage = 10f;
        public float attackRange = 10f;
        public float attackInterval = 1.0f;
        public float projectileSpeed = 15f;
        
        [Header("성장")]
        public int maxLevel = 5;
    }
}