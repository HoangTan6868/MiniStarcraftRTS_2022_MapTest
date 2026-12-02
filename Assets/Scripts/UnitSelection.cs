using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class UnitSelection : MonoBehaviour
{
    public enum UnitRole
    {
        Pawn,
        Warrior
    }

    public enum UnitActionState
    {
        Idle = 0,
        Run = 1,
        Action1 = 2, // Pawn: Chop | Warrior: Attack
        Action2 = 3  // Pawn: Mine / Collect
    }

    [Header("Phân loại lính")]
    public UnitRole unitRole = UnitRole.Pawn;

    [Header("Thông số di chuyển & thu hoạch")]
    public float moveSpeed = 2f;
    public float interactRange = 1.2f; // Khoảng cách đứng sát cây/mỏ vàng
    public float chopInterval = 1.0f;  // Tốc độ vung rìu (1 giây / nhát)
    public int chopDamage = 1;         // Sát thương mỗi nhát chặt

    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private Rigidbody2D rb;
    private Color originalColor;

    private bool isMoving = false;
    public bool IsSelected { get; private set; }

    private Vector2 targetPosition;
    private Vector2 lastPosition;
    private float stuckTimer = 0f;

    // Mục tiêu tài nguyên hiện tại (chỉ dùng cho Pawn)
    private TreeResource targetTree;
    private GoldMineResource targetGoldMine;
    private float actionTimer = 0f;

    private UnitActionState currentState = UnitActionState.Idle;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();

        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        originalColor = spriteRenderer.color;
        targetPosition = rb.position;
        lastPosition = rb.position;
    }

    void Update()
    {
        UnitCombat combat = GetComponent<UnitCombat>();
        if (combat != null && combat.IsInCombat) return;
        // Chỉ Pawn mới được phép xử lý chặt cây và nhặt vàng
        if (unitRole == UnitRole.Pawn)
        {
            HandlePawnResourceWork();
        }
    }

    void FixedUpdate()
    {
        if (isMoving)
        {
            Vector2 direction = targetPosition - rb.position;
            float distance = direction.magnitude;

            // Nếu đang đi tới cây hoặc mỏ vàng thì dừng ở tầm interactRange
            float stopDistance = (targetTree != null || targetGoldMine != null) ? interactRange : 0.05f;

            if (distance <= stopDistance)
            {
                isMoving = false;
                rb.velocity = Vector2.zero;
                stuckTimer = 0f;

                // Nếu không có mục tiêu tài nguyên thì đứng yên
                if (targetTree == null && targetGoldMine == null)
                {
                    SetState(UnitActionState.Idle);
                }
                return;
            }

            rb.velocity = direction.normalized * moveSpeed;

            float movedDistance = Vector2.Distance(rb.position, lastPosition);
            if (movedDistance < 0.005f)
            {
                stuckTimer += Time.fixedDeltaTime;
                if (stuckTimer > 0.5f)
                {
                    StopMoving();
                }
            }
            else
            {
                stuckTimer = 0f;
            }

            lastPosition = rb.position;
        }
        else
        {
            rb.velocity = Vector2.zero;
        }
    }

    private void HandlePawnResourceWork()
    {
        // 1. Xử lý chặt cây
        if (targetTree != null)
        {
            if (targetTree.IsDepleted)
            {
                targetTree = null;
                StopMoving();
                return;
            }

            float distToTree = Vector2.Distance(rb.position, targetTree.transform.position);
            if (distToTree <= interactRange + 0.1f)
            {
                isMoving = false;
                rb.velocity = Vector2.zero;
                FlipTowards(targetTree.transform.position.x);
                SetState(UnitActionState.Action1); // Bật animation Chop

                actionTimer += Time.deltaTime;
                if (actionTimer >= chopInterval)
                {
                    actionTimer = 0f;
                    bool treeDestroyed = targetTree.TakeChopDamage(chopDamage);
                    if (treeDestroyed)
                    {
                        targetTree = null;
                        StopMoving();
                    }
                }
            }
        }
        // 2. Xử lý nhặt vàng
        else if (targetGoldMine != null)
        {
            if (!targetGoldMine.IsFull)
            {
                targetGoldMine = null;
                StopMoving();
                return;
            }

            float distToMine = Vector2.Distance(rb.position, targetGoldMine.transform.position);
            if (distToMine <= interactRange + 0.1f)
            {
                isMoving = false;
                rb.velocity = Vector2.zero;
                FlipTowards(targetGoldMine.transform.position.x);
                SetState(UnitActionState.Action2); // Bật animation Mine

                // Thu hoạch ngay khi tới nơi (hoặc có thể thêm thời gian chờ nếu muốn)
                targetGoldMine.CollectGold();
                targetGoldMine = null;
                Invoke(nameof(StopMoving), 0.5f); // Giữ dáng nhặt vàng 0.5s cho đẹp rồi về Idle
            }
        }
    }

    // --- CÁC HÀM RA LỆNH TỪ SELECTION MANAGER ---

    // Ra lệnh đi tới vị trí trống (hủy lệnh chặt cây/nhặt vàng cũ)
    public void MoveTo(Vector3 destination)
    {
        GetComponent<UnitCombat>()?.ClearCombatTarget();
        CancelInvoke(nameof(StopMoving));
        targetTree = null;
        targetGoldMine = null;
        actionTimer = 0f;

        StartMoveToPoint(destination);
    }

    // Ra lệnh chặt cây (Chỉ có tác dụng nếu là Pawn)
    public void CommandChopTree(TreeResource tree)
    {
        if (unitRole != UnitRole.Pawn || tree == null || tree.IsDepleted) return;

        CancelInvoke(nameof(StopMoving));
        targetGoldMine = null;
        targetTree = tree;
        actionTimer = 0f;

        StartMoveToPoint(tree.transform.position);
    }

    // Ra lệnh nhặt vàng (Chỉ có tác dụng nếu là Pawn)
    public void CommandCollectGold(GoldMineResource mine)
    {
        if (unitRole != UnitRole.Pawn || mine == null || !mine.IsFull) return;

        CancelInvoke(nameof(StopMoving));
        targetTree = null;
        targetGoldMine = mine;
        actionTimer = 0f;

        StartMoveToPoint(mine.transform.position);
    }

    private void StartMoveToPoint(Vector3 destination)
    {
        targetPosition = new Vector2(destination.x, destination.y);
        lastPosition = rb.position;
        stuckTimer = 0f;

        FlipTowards(targetPosition.x);

        float stopDistance = (targetTree != null || targetGoldMine != null) ? interactRange : 0.05f;
        if (Vector2.Distance(rb.position, targetPosition) > stopDistance)
        {
            isMoving = true;
            SetState(UnitActionState.Run);
        }
        else
        {
            isMoving = false;
            rb.velocity = Vector2.zero;
        }
    }

    public void SetState(UnitActionState newState)
    {
        if (currentState == newState) return;

        currentState = newState;
        if (animator != null)
        {
            animator.SetInteger("State", (int)currentState);
        }
    }

    public void StopMoving()
    {
        isMoving = false;
        rb.velocity = Vector2.zero;
        stuckTimer = 0f;
        SetState(UnitActionState.Idle);
    }

    public void SetSelected(bool selected)
    {
        IsSelected = selected;
        spriteRenderer.color = IsSelected ? new Color(0.6f, 1f, 0.6f, 1f) : originalColor;
    }

    public void FlipTowards(float targetX)
    {
        float directionX = targetX - rb.position.x;
        if (Mathf.Abs(directionX) > 0.01f)
        {
            spriteRenderer.flipX = directionX < 0;
        }
    }
}