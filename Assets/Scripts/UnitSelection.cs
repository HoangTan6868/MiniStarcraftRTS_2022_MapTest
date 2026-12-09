using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class UnitSelection : MonoBehaviour
{
    public enum UnitRole { Pawn, Warrior }

    public enum UnitActionState
    {
        Idle = 0,
        Run = 1,
        Action1 = 2,
        Action2 = 3
    }

    [Header("Phân loại lính")]
    public UnitRole unitRole = UnitRole.Pawn;

    [Header("Thông số di chuyển & thu hoạch")]
    public float moveSpeed = 2.6f;
    public float interactRange = 1.35f;
    public float chopInterval = 1.0f;
    public int chopDamage = 1;

    [Header("Giãn đội hình (Không chặn cứng nhau)")]
    public float separationRadius = 0.55f;
    public float separationStrength = 1.35f;

    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private Rigidbody2D rb;
    private Collider2D footCollider;
    private Color originalColor;

    private bool isMoving = false;
    public bool IsSelected { get; private set; }
    public bool IsMoving => isMoving;

    private List<Vector2> pathWaypoints = new List<Vector2>();
    private int currentWaypointIndex = 0;

    private bool isCombatChasing = false;
    private float combatChaseSpeed = 2.6f;

    private Vector2 lastPosition;
    private float stuckTimer = 0f;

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
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        SetupSmoothFootCollider();

        originalColor = spriteRenderer.color;
        lastPosition = rb.position;
    }

    void Start()
    {
        // Tắt va chạm cứng giữa các đơn vị lính để không chặn nhau trên cầu hay quanh mỏ
        UnitSelection[] allUnits = FindObjectsByType<UnitSelection>(FindObjectsSortMode.None);
        foreach (UnitSelection other in allUnits)
        {
            if (other != null && other != this && other.footCollider != null && footCollider != null)
            {
                Physics2D.IgnoreCollision(footCollider, other.footCollider, true);
            }
        }
    }

    private void SetupSmoothFootCollider()
    {
        float scaleFactor = Mathf.Max(0.1f, Mathf.Abs(transform.localScale.x));

        foreach (BoxCollider2D box in GetComponents<BoxCollider2D>())
        {
            if (!box.isTrigger)
                Destroy(box);
        }

        CircleCollider2D circle = null;
        foreach (CircleCollider2D c in GetComponents<CircleCollider2D>())
        {
            if (!c.isTrigger) { circle = c; break; }
        }

        if (circle == null)
            circle = gameObject.AddComponent<CircleCollider2D>();

        circle.radius = 0.26f / scaleFactor;
        circle.offset = new Vector2(0f, -0.15f / scaleFactor);
        footCollider = circle;
    }

    void Update()
    {
        UnitCombat combat = GetComponent<UnitCombat>();
        if (combat != null && combat.IsInCombat)
        {
            return;
        }

        if (unitRole == UnitRole.Pawn)
        {
            HandlePawnResourceWork();
        }
    }

    void FixedUpdate()
    {
        if (!isMoving || pathWaypoints.Count == 0 || currentWaypointIndex >= pathWaypoints.Count)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        if (targetTree != null && IsInReach(targetTree))
        {
            ArriveDestination();
            return;
        }
        if (targetGoldMine != null && IsInReach(targetGoldMine))
        {
            ArriveDestination();
            return;
        }

        float currentSpeed = isCombatChasing ? combatChaseSpeed : moveSpeed;
        StepAlongPath(currentSpeed);
    }

    public void StepAlongPath(float speed)
    {
        if (pathWaypoints.Count == 0 || currentWaypointIndex >= pathWaypoints.Count)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        Vector2 currentTarget = pathWaypoints[currentWaypointIndex];
        Vector2 toWaypoint = currentTarget - rb.position;
        float distToWaypoint = toWaypoint.magnitude;

        if (distToWaypoint <= 0.16f)
        {
            currentWaypointIndex++;
            if (currentWaypointIndex >= pathWaypoints.Count)
            {
                ArriveDestination();
                return;
            }
            currentTarget = pathWaypoints[currentWaypointIndex];
            toWaypoint = currentTarget - rb.position;
        }

        Vector2 moveDir = toWaypoint.normalized;
        Vector2 separation = CalculateSeparationForce();
        Vector2 finalDir = (moveDir + separation).normalized;

        // Cơ chế thoát kẹt 3 tầng
        if (Vector2.Distance(rb.position, lastPosition) < 0.005f)
        {
            stuckTimer += Time.fixedDeltaTime;

            if (stuckTimer > 0.12f)
            {
                Vector2 perpRight = new Vector2(moveDir.y, -moveDir.x);
                Vector2 perpLeft = -perpRight;
                bool rightClear = !Physics2D.CircleCast(rb.position, 0.24f, perpRight, 0.35f);
                Vector2 slideDir = rightClear ? perpRight : perpLeft;
                finalDir = (moveDir * 0.35f + slideDir * 0.95f).normalized;
            }

            if (stuckTimer > 0.6f && stuckTimer < 0.65f)
            {
                Vector2 finalGoal = pathWaypoints[pathWaypoints.Count - 1];
                RequestPathTo(finalGoal);
            }

            if (stuckTimer > 1.1f)
            {
                stuckTimer = 0f;
                if (GridPathfinder.Instance != null)
                {
                    Vector2 safePos = GridPathfinder.Instance.GetClosestWalkablePoint(rb.position);
                    rb.position = Vector2.MoveTowards(rb.position, safePos, 0.45f);
                }
            }
        }
        else
        {
            stuckTimer = 0f;
        }

        rb.velocity = finalDir * speed;
        FlipTowards(rb.position.x + moveDir.x);
        lastPosition = rb.position;
    }

    private Vector2 CalculateSeparationForce()
    {
        Vector2 force = Vector2.zero;
        Collider2D[] nearby = Physics2D.OverlapCircleAll(rb.position, separationRadius);

        foreach (Collider2D col in nearby)
        {
            if (col.gameObject == gameObject || col.isTrigger) continue;
            if (col.GetComponentInParent<UnitSelection>() != null)
            {
                Vector2 diff = rb.position - (Vector2)col.transform.position;
                float dist = diff.magnitude;
                if (dist > 0.001f)
                {
                    force += diff.normalized * ((separationRadius - dist) / separationRadius);
                }
            }
        }
        return force * separationStrength;
    }

    private void ArriveDestination()
    {
        isMoving = false;
        isCombatChasing = false;
        rb.velocity = Vector2.zero;
        stuckTimer = 0f;
        pathWaypoints.Clear();

        if (targetTree == null && targetGoldMine == null)
        {
            SetState(UnitActionState.Idle);
        }
    }

    private void HandlePawnResourceWork()
    {
        if (targetTree != null)
        {
            if (targetTree.IsDepleted)
            {
                targetTree = null;
                StopMoving();
                return;
            }

            if (IsInReach(targetTree))
            {
                isMoving = false;
                rb.velocity = Vector2.zero;
                FlipTowards(targetTree.transform.position.x);
                SetState(UnitActionState.Action1);

                actionTimer += Time.deltaTime;
                if (actionTimer >= chopInterval)
                {
                    actionTimer = 0f;
                    bool treeDestroyed = targetTree.TakeChopDamage(chopDamage);
                    if (treeDestroyed)
                    {
                        targetTree = null;
                        StopMoving();
                        GridPathfinder.Instance?.UpdateWalkableStates();
                    }
                }
            }
        }
        else if (targetGoldMine != null)
        {
            if (!targetGoldMine.IsFull)
            {
                targetGoldMine = null;
                StopMoving();
                return;
            }

            if (IsInReach(targetGoldMine))
            {
                isMoving = false;
                rb.velocity = Vector2.zero;
                FlipTowards(targetGoldMine.transform.position.x);
                SetState(UnitActionState.Action2);

                targetGoldMine.CollectGold();
                targetGoldMine = null;
                Invoke(nameof(StopMoving), 0.5f);
            }
        }
    }

    private bool IsInReach(Component target)
    {
        if (target == null) return false;

        Collider2D col = target.GetComponent<Collider2D>();
        Vector2 edgePoint = col != null
            ? col.ClosestPoint(rb.position)
            : (Vector2)target.transform.position;

        return Vector2.Distance(rb.position, edgePoint) <= 0.7f;
    }

    public void MoveTo(Vector3 destination)
    {
        isCombatChasing = false;
        GetComponent<UnitCombat>()?.ClearCombatTarget();
        CancelInvoke(nameof(StopMoving));
        targetTree = null;
        targetGoldMine = null;
        actionTimer = 0f;

        RequestPathTo(destination);
    }

    public void FollowCombatDestination(Vector2 destination, float speed)
    {
        targetTree = null;
        targetGoldMine = null;
        isCombatChasing = true;
        combatChaseSpeed = speed;

        if (!isMoving || pathWaypoints.Count == 0 ||
            Vector2.Distance(pathWaypoints[pathWaypoints.Count - 1], destination) > 0.6f)
        {
            RequestPathTo(destination);
        }
    }

    public void CommandChopTree(TreeResource tree)
    {
        if (unitRole != UnitRole.Pawn || tree == null || tree.IsDepleted) return;

        isCombatChasing = false;
        CancelInvoke(nameof(StopMoving));
        targetGoldMine = null;
        targetTree = tree;
        actionTimer = 0f;

        RequestPathTo(tree.transform.position);
    }

    public void CommandCollectGold(GoldMineResource mine)
    {
        if (unitRole != UnitRole.Pawn || mine == null || !mine.IsFull) return;

        isCombatChasing = false;
        CancelInvoke(nameof(StopMoving));
        targetTree = null;
        targetGoldMine = mine;
        actionTimer = 0f;

        RequestPathTo(mine.transform.position);
    }

    private void RequestPathTo(Vector2 destination)
    {
        lastPosition = rb.position;
        stuckTimer = 0f;

        if (GridPathfinder.Instance != null)
            pathWaypoints = GridPathfinder.Instance.FindPath(rb.position, destination);
        else
            pathWaypoints = new List<Vector2> { destination };

        currentWaypointIndex = 0;

        if (pathWaypoints.Count > 0)
        {
            isMoving = true;
            SetState(UnitActionState.Run);
            FlipTowards(pathWaypoints[0].x);
        }
        else
        {
            StopMoving();
        }
    }

    public void SetState(UnitActionState newState)
    {
        if (currentState == newState) return;
        currentState = newState;
        if (animator != null) animator.SetInteger("State", (int)currentState);
    }

    public void StopMoving()
    {
        isMoving = false;
        isCombatChasing = false;
        if (rb != null) rb.velocity = Vector2.zero;
        stuckTimer = 0f;
        pathWaypoints.Clear();
        SetState(UnitActionState.Idle);
    }

    public void SetSelected(bool selected)
    {
        IsSelected = selected;
        spriteRenderer.color = IsSelected ? new Color(0.6f, 1f, 0.6f, 1f) : originalColor;
    }

    public void FlipTowards(float targetX)
    {
        if (transform.localScale.x < 0)
            transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);

        float directionX = targetX - rb.position.x;
        if (Mathf.Abs(directionX) > 0.01f)
        {
            spriteRenderer.flipX = directionX < 0;
        }
    }
}