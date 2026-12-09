using UnityEngine;

[RequireComponent(typeof(Health))]
public class UnitCombat : MonoBehaviour
{
    public enum UnitAnimState
    {
        Idle = 0,
        Run = 1,
        Action1 = 2, // Warrior: Attack | Archer: Attack
        Action2 = 3
    }

    [Header("Chỉ số Chiến đấu")]
    [Tooltip("Tầm phát hiện và tự động lao vào đánh địch xung quanh")]
    public float aggroRange = 6f;

    [Tooltip("Tầm đánh thực tế (Warrior ~ 1.2f | Archer ~ 5.0f)")]
    public float attackRange = 1.2f;

    [Tooltip("Thời gian hồi giữa 2 đòn đánh (giây)")]
    public float attackCooldown = 1.2f;

    [Tooltip("Tốc độ di chuyển khi đuổi theo mục tiêu")]
    public float chaseSpeed = 3f;

    [Header("Cấu hình Đánh xa (Chỉ gán cho Archer)")]
    [Tooltip("Để trống = Đánh cận chiến (Warrior) | Gán Arrow Prefab = Bắn tầm xa (Archer)")]
    public GameObject projectilePrefab;
    public Transform firePoint;

    [Header("Animation State")]
    public Animator animator;
    [Tooltip("Tên tham số Integer trong Animator Controller")]
    public string stateParamName = "State";

    private Health myHealth;
    private Health currentTarget;
    private float cooldownTimer = 0f;
    private bool isManualTarget = false;
    private UnitAnimState currentState = UnitAnimState.Idle;

    // Thuộc tính giúp UnitSelection biết lính đang bận chiến đấu hay không
    public bool IsInCombat => currentTarget != null && !currentTarget.IsDead;
    private System.Collections.Generic.List<Vector2> chasePath = new System.Collections.Generic.List<Vector2>();
    private int chaseWaypointIndex = 0;
    private float repathTimer = 0f;

    void Awake()
    {
        myHealth = GetComponent<Health>();
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
    }

    void Update()
    {
        if (myHealth == null || myHealth.IsDead) return;

        cooldownTimer += Time.deltaTime;

        // Xóa mục tiêu nếu địch đã chết hoặc chạy quá xa khỏi tầm truy đuổi
        if (currentTarget != null)
        {
            float distToTarget = Vector2.Distance(transform.position, currentTarget.transform.position);
            if (currentTarget.IsDead || (!isManualTarget && distToTarget > aggroRange * 1.3f))
            {
                ClearCombatTarget();
            }
        }

        // Tự động tìm kẻ địch gần nhất nếu chưa có mục tiêu
        if (currentTarget == null)
        {
            currentTarget = FindNearestEnemy();
        }

        // Thực hiện truy đuổi và tấn công
        if (currentTarget != null)
        {
            EngageTarget();
        }
    }

    public void CommandAttackTarget(Health target)
    {
        if (target == null || target.IsDead || target.team == myHealth.team) return;

        currentTarget = target;
        isManualTarget = true;
    }

    public void ClearCombatTarget()
    {
        if (currentTarget != null)
        {
            currentTarget = null;
            isManualTarget = false;
            SetAnimState(UnitAnimState.Idle);
        }
    }

    private void EngageTarget()
    {
        float distance = Vector2.Distance(transform.position, currentTarget.transform.position);
        UnitSelection mover = GetComponent<UnitSelection>();

        if (distance > attackRange)
        {
            SetAnimState(UnitAnimState.Run);

            if (mover != null)
            {
                mover.FollowCombatDestination(currentTarget.transform.position, chaseSpeed);
            }
            else
            {
                FaceTarget(currentTarget.transform.position);
                transform.position = Vector2.MoveTowards(transform.position, currentTarget.transform.position, chaseSpeed * Time.deltaTime);
            }
        }
        else
        {
            if (mover != null) mover.StopMoving();
            FaceTarget(currentTarget.transform.position);
            SetAnimState(UnitAnimState.Action1);

            if (cooldownTimer >= attackCooldown)
            {
                cooldownTimer = 0f;
                PerformAttack();
            }
        }
    }

    private void PerformAttack()
    {
        float attackDamage = myHealth.damage > 0f ? myHealth.damage : 15f;

        if (projectilePrefab != null)
        {
            // ARCHER: Bắn mũi tên
            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
            GameObject arrowObj = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);

            ArrowProjectile arrow = arrowObj.GetComponent<ArrowProjectile>();
            if (arrow != null)
            {
                arrow.Setup(currentTarget, attackDamage);
            }
        }
        else
        {
            // WARRIOR: Chém cận chiến
            currentTarget.TakeDamage(attackDamage);
        }
    }

    private void SetAnimState(UnitAnimState newState)
    {
        if (currentState == newState) return;
        currentState = newState;

        if (animator != null && !string.IsNullOrEmpty(stateParamName))
        {
            animator.SetInteger(stateParamName, (int)newState);
        }
    }

    private Health FindNearestEnemy()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, aggroRange);
        Health nearest = null;
        float minDistance = Mathf.Infinity;

        foreach (Collider2D hit in hits)
        {
            if (hit.isTrigger && hit.GetComponent<DefenseTower>() != null)
                continue;

            Health otherHealth = hit.GetComponentInParent<Health>();
            if (otherHealth == null || otherHealth.IsDead) continue;

            if (otherHealth.team != myHealth.team)
            {
                float dist = Vector2.Distance(transform.position, otherHealth.transform.position);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    nearest = otherHealth;
                }
            }
        }

        return nearest;
    }

    private void FaceTarget(Vector3 targetPos)
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            if (transform.localScale.x < 0)
                transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);

            if (Mathf.Abs(targetPos.x - transform.position.x) > 0.01f)
                sr.flipX = targetPos.x < transform.position.x;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.9f, 0.1f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, aggroRange);

        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}