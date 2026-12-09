using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CircleCollider2D))]
[RequireComponent(typeof(Health))]
public class DefenseTower : MonoBehaviour
{
    [Header("Cấu hình Tầm bắn & Tốc độ bắn")]
    [Tooltip("Bán kính vùng bảo vệ quanh tháp")]
    public float attackRange = 5f;
    
    [Tooltip("Thời gian giãn cách giữa các phát bắn (giây)")]
    public float fireInterval = 1.5f;

    [Header("Mũi tên & Điểm xuất phát")]
    public GameObject arrowPrefab;
    [Tooltip("Điểm bắn trên đỉnh tháp (để trống sẽ bắn từ tâm tháp)")]
    public Transform firePoint;

    private CircleCollider2D rangeCollider;
    private Health towerHealth;
    private float fireTimer = 0f;

    // Danh sách quân địch đang nằm trong vùng bảo vệ
    private List<Health> enemiesInRange = new List<Health>();

    void Awake()
    {
        towerHealth = GetComponent<Health>();
        rangeCollider = GetComponent<CircleCollider2D>();
        
        rangeCollider.isTrigger = true;
        rangeCollider.radius = attackRange;
    }

    // Tự động cập nhật vòng tròn collider ngay khi chỉnh attackRange trong Inspector
    void OnValidate()
    {
        CircleCollider2D col = GetComponent<CircleCollider2D>();
        if (col != null)
        {
            col.isTrigger = true;
            col.radius = attackRange;
        }
    }

    void Update()
    {
        if (towerHealth.IsDead) return;

        // Dọn dẹp các mục tiêu đã chết hoặc bị hủy khỏi danh sách
        enemiesInRange.RemoveAll(enemy => enemy == null || enemy.IsDead);

        // Tìm mục tiêu gần nhất trong vùng
        Health currentTarget = GetClosestEnemy();

        if (currentTarget != null)
        {
            fireTimer += Time.deltaTime;
            if (fireTimer >= fireInterval)
            {
                fireTimer = 0f;
                ShootArrow(currentTarget);
            }
        }
        else
        {
            // Hồi sẵn phát bắn để khi địch vừa bước vào là bắn ngay
            fireTimer = fireInterval;
        }
    }

    private Health GetClosestEnemy()
    {
        Health closest = null;
        float minDistance = Mathf.Infinity;

        foreach (Health enemy in enemiesInRange)
        {
            float dist = Vector2.Distance(transform.position, enemy.transform.position);
            if (dist < minDistance)
            {
                minDistance = dist;
                closest = enemy;
            }
        }

        return closest;
    }

    private void ShootArrow(Health target)
    {
        if (arrowPrefab == null)
        {
            Debug.LogWarning("[DefenseTower] Chưa gán Arrow Prefab!");
            return;
        }

        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
        GameObject arrowObj = Instantiate(arrowPrefab, spawnPos, Quaternion.identity);

        ArrowProjectile arrow = arrowObj.GetComponent<ArrowProjectile>();
        if (arrow != null)
        {
            // Lấy trực tiếp chỉ số damage từ component Health của Tower
            float towerDamage = towerHealth.damage > 0 ? towerHealth.damage : 15f;
            arrow.Setup(target, towerDamage);
        }
    }

    // Phát hiện khi có đối tượng bước vào vùng bảo vệ
    void OnTriggerEnter2D(Collider2D other)
    {
        Health unitHealth = other.GetComponent<Health>();
        if (unitHealth == null || unitHealth.IsDead) return;

        bool isOpponent = unitHealth.team != towerHealth.team;
        bool isTargetableUnit = unitHealth.entityType == Health.EntityType.Warrior 
                             || unitHealth.entityType == Health.EntityType.Pawn
                             || unitHealth.entityType == Health.EntityType.Archer;

        if (isOpponent && isTargetableUnit && !enemiesInRange.Contains(unitHealth))
        {
            enemiesInRange.Add(unitHealth);
        }
    }

    // Xóa khỏi danh sách khi địch chạy thoát ra khỏi vùng bảo vệ
    void OnTriggerExit2D(Collider2D other)
    {
        Health unitHealth = other.GetComponent<Health>();
        if (unitHealth != null && enemiesInRange.Contains(unitHealth))
        {
            enemiesInRange.Remove(unitHealth);
        }
    }

    // Vẽ vòng tròn tầm bắn màu đỏ trong cửa sổ Scene để dễ căn chỉnh quanh Nhà chính
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}