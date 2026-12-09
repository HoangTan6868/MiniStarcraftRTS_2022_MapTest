using System.Collections.Generic;
using UnityEngine;

public class EnemyAIController : MonoBehaviour
{
    public static EnemyAIController Instance { get; private set; }

    [Header("Căn cứ chính của Bot (Kéo MainBase (1) vào đây)")]
    public Health enemyMainBase;

    [Header("Prefab phe Enemy")]
    public GameObject enemyPawnPrefab;
    public GameObject enemyWarriorPrefab;
    public GameObject enemyArcherPrefab;
    public GameObject enemyHousePrefab;
    public GameObject enemyBarracksPrefab;

    [Header("Tài nguyên khởi đầu của Bot")]
    public int aiMeat = 60;
    public int aiWood = 60;
    public int aiGold = 40;
    public int aiBarracksLevel = 1;

    [Header("Chiến thuật của Bot")]
    public float aiTickInterval = 1.0f;     // Chu kỳ ra quyết định (1 giây/lần)
    public int desiredPawnCount = 3;        // Số dân tối đa Bot duy trì
    public int attackArmyThreshold = 3;     // Đủ 3 lính chiến đấu trở lên sẽ kéo đi đánh
    public float harvestRate = 10f;         // Lượng tài nguyên Bot thu mỗi nhịp

    private float tickTimer = 0f;
    private float meatTimer = 0f;
    private float lastBaseHealth = -1f;

    private class PawnTask
    {
        public TreeResource targetTree;
        public GoldMineResource targetMine;
        public float workTimer;
    }
    private Dictionary<UnitSelection, PawnTask> pawnTasks = new Dictionary<UnitSelection, PawnTask>();

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (enemyMainBase != null)
            lastBaseHealth = enemyMainBase.CurrentHealth;
    }

    void Update()
    {
        // Tự động tăng thịt cho Bot giống Player
        meatTimer += Time.deltaTime;
        if (meatTimer >= 10f)
        {
            meatTimer = 0f;
            aiMeat += 5;
        }

        UpdateEnemyPawnsWork();

        tickTimer += Time.deltaTime;
        if (tickTimer >= aiTickInterval)
        {
            tickTimer = 0f;
            RunAIDecisionCycle();
        }
    }

    private void RunAIDecisionCycle()
    {
        Health[] allEntities = FindObjectsByType<Health>(FindObjectsSortMode.None);

        List<UnitSelection> enemyPawns = new List<UnitSelection>();
        List<UnitCombat> enemyCombatUnits = new List<UnitCombat>();
        List<Health> enemyBuildings = new List<Health>();
        List<Health> playerTargets = new List<Health>();

        int currentDensity = 0;
        int maxDensity = 0;

        foreach (Health h in allEntities)
        {
            if (h == null || h.IsDead) continue;

            if (h.team == Health.Team.Enemy)
            {
                if (h.entityType == Health.EntityType.Building)
                {
                    enemyBuildings.Add(h);
                    maxDensity += h.densityBonus;
                }
                else
                {
                    currentDensity++;
                    if (h.entityType == Health.EntityType.Pawn)
                    {
                        UnitSelection sel = h.GetComponent<UnitSelection>();
                        if (sel != null) enemyPawns.Add(sel);
                    }
                    else
                    {
                        UnitCombat combat = h.GetComponent<UnitCombat>();
                        if (combat != null) enemyCombatUnits.Add(combat);
                    }
                }
            }
            else if (h.team == Health.Team.Player)
            {
                playerTargets.Add(h);
            }
        }

        if (enemyBuildings.Count == 0) return;

        Transform baseAnchor = enemyMainBase != null ? enemyMainBase.transform : enemyBuildings[0].transform;

        // 1. Giao việc chặt cây & nhặt vàng cho Pawn của Bot
        AssignIdlePawnsToGather(enemyPawns);

        // 2. Xây thêm House nếu sắp đầy dân số
        if (currentDensity >= maxDensity - 1 && maxDensity < 25 && enemyHousePrefab != null)
        {
            if (aiWood >= 40 && aiGold >= 10)
            {
                aiWood -= 40;
                aiGold -= 10;
                SpawnBuildingNear(enemyHousePrefab, baseAnchor.position, 3.5f);
            }
        }

        // 3. Xây Barracks nếu Bot chưa có nhà lính
        bool hasBarracks = enemyBuildings.Exists(b => b.GetComponent<BuildingProduction>() != null
            && b.GetComponent<BuildingProduction>().buildingType == BuildingProduction.BuildingType.Barracks);

        if (!hasBarracks && enemyBarracksPrefab != null && aiWood >= 80 && aiGold >= 40)
        {
            aiWood -= 80;
            aiGold -= 40;
            SpawnBuildingNear(enemyBarracksPrefab, baseAnchor.position, 4.0f);
        }

        // 4. Đẻ thêm Pawn nếu thiếu dân
        if (enemyPawns.Count < desiredPawnCount && currentDensity < maxDensity && enemyPawnPrefab != null)
        {
            if (aiMeat >= 25)
            {
                aiMeat -= 25;
                SpawnUnitNear(enemyPawnPrefab, baseAnchor.position);
                currentDensity++;
            }
        }

        // 5. Đẻ Warrior và Archer
        if (currentDensity < maxDensity)
        {
            bool preferArcher = enemyCombatUnits.Count % 2 == 1;

            if (preferArcher && enemyArcherPrefab != null && aiMeat >= 35 && aiWood >= 30 && aiGold >= 15)
            {
                aiMeat -= 35; aiWood -= 30; aiGold -= 15;
                Health unit = SpawnUnitNear(enemyArcherPrefab, baseAnchor.position);
                unit?.ApplyUpgradeLevel(aiBarracksLevel);
            }
            else if (enemyWarriorPrefab != null && aiMeat >= 40 && aiWood >= 10 && aiGold >= 20)
            {
                aiMeat -= 40; aiWood -= 10; aiGold -= 20;
                Health unit = SpawnUnitNear(enemyWarriorPrefab, baseAnchor.position);
                unit?.ApplyUpgradeLevel(aiBarracksLevel);
            }
        }

        // 6. Nâng cấp sức mạnh quân đội khi dư tài nguyên
        if (aiBarracksLevel < 3 && aiWood >= 120 && aiGold >= 100)
        {
            aiWood -= 120;
            aiGold -= 100;
            aiBarracksLevel++;
            foreach (var combat in enemyCombatUnits)
                combat.GetComponent<Health>()?.ApplyUpgradeLevel(aiBarracksLevel);
        }

        // 7. Phòng thủ nhà chính hoặc kéo quân tổng tấn công Player
        bool baseUnderAttack = false;
        if (enemyMainBase != null)
        {
            if (enemyMainBase.CurrentHealth < lastBaseHealth)
                baseUnderAttack = true;
            lastBaseHealth = enemyMainBase.CurrentHealth;
        }

        if (baseUnderAttack && enemyCombatUnits.Count > 0)
        {
            Health closestThreat = FindClosestHealth(baseAnchor.position, playerTargets);
            if (closestThreat != null)
            {
                foreach (var unit in enemyCombatUnits)
                    unit.CommandAttackTarget(closestThreat);
            }
        }
        else if (enemyCombatUnits.Count >= attackArmyThreshold && playerTargets.Count > 0)
        {
            foreach (var unit in enemyCombatUnits)
            {
                if (!unit.IsInCombat)
                {
                    Health target = FindClosestHealth(unit.transform.position, playerTargets);
                    if (target != null)
                        unit.CommandAttackTarget(target);
                }
            }
        }
    }

    private void AssignIdlePawnsToGather(List<UnitSelection> pawns)
    {
        TreeResource[] trees = FindObjectsByType<TreeResource>(FindObjectsSortMode.None);
        GoldMineResource[] mines = FindObjectsByType<GoldMineResource>(FindObjectsSortMode.None);

        for (int i = 0; i < pawns.Count; i++)
        {
            UnitSelection pawn = pawns[i];
            if (pawn == null) continue;

            if (!pawnTasks.ContainsKey(pawn))
                pawnTasks[pawn] = new PawnTask();

            PawnTask task = pawnTasks[pawn];

            if (task.targetTree != null && task.targetTree.IsDepleted) task.targetTree = null;
            if (task.targetMine != null && !task.targetMine.IsFull) task.targetMine = null;

            if (task.targetTree == null && task.targetMine == null)
            {
                if (i == 0 || aiGold < aiWood)
                    task.targetMine = FindClosestFullMine(pawn.transform.position, mines);

                if (task.targetMine == null)
                    task.targetTree = FindClosestTree(pawn.transform.position, trees);

                if (task.targetMine != null)
                    pawn.MoveTo(task.targetMine.transform.position);
                else if (task.targetTree != null)
                    pawn.MoveTo(task.targetTree.transform.position);
            }
        }
    }

    private void UpdateEnemyPawnsWork()
    {
        List<UnitSelection> keys = new List<UnitSelection>(pawnTasks.Keys);
        foreach (UnitSelection pawn in keys)
        {
            if (pawn == null)
            {
                pawnTasks.Remove(pawn);
                continue;
            }

            PawnTask task = pawnTasks[pawn];

            if (task.targetTree != null && !task.targetTree.IsDepleted)
            {
                Collider2D treeCol = task.targetTree.GetComponent<Collider2D>();
                Vector2 edgePoint = treeCol != null
                    ? treeCol.ClosestPoint(pawn.transform.position)
                    : (Vector2)task.targetTree.transform.position;

                if (Vector2.Distance(pawn.transform.position, edgePoint) <= 0.75f)
                {
                    pawn.StopMoving();
                    pawn.FlipTowards(task.targetTree.transform.position.x);
                    pawn.SetState(UnitSelection.UnitActionState.Action1);

                    task.workTimer += Time.deltaTime;
                    if (task.workTimer >= 1.2f)
                    {
                        task.workTimer = 0f;

                        int playerWoodBefore = ResourceManager.Instance != null ? ResourceManager.Instance.wood : 0;
                        bool treeDestroyed = task.targetTree.TakeChopDamage(1);

                        // Chuyển phần gỗ cây rơi ra sang kho của Bot thay vì cộng vào HUD người chơi
                        if (ResourceManager.Instance != null)
                        {
                            int gained = ResourceManager.Instance.wood - playerWoodBefore;
                            if (gained > 0)
                            {
                                ResourceManager.Instance.AddWood(-gained);
                                aiWood += gained;
                            }
                            else
                            {
                                aiWood += Mathf.RoundToInt(harvestRate);
                            }
                        }

                        if (treeDestroyed)
                        {
                            task.targetTree = null;
                            pawn.StopMoving();
                            GridPathfinder.Instance?.UpdateWalkableStates();
                        }
                    }
                }
            }
            else if (task.targetMine != null && task.targetMine.IsFull)
            {
                Collider2D mineCol = task.targetMine.GetComponent<Collider2D>();
                Vector2 edgePoint = mineCol != null
                    ? mineCol.ClosestPoint(pawn.transform.position)
                    : (Vector2)task.targetMine.transform.position;

                if (Vector2.Distance(pawn.transform.position, edgePoint) <= 0.75f)
                {
                    pawn.StopMoving();
                    pawn.FlipTowards(task.targetMine.transform.position.x);
                    pawn.SetState(UnitSelection.UnitActionState.Action2);

                    task.workTimer += Time.deltaTime;
                    if (task.workTimer >= 1.5f)
                    {
                        task.workTimer = 0f;
                        aiGold += Mathf.RoundToInt(harvestRate);
                    }
                }
            }
        }
    }

    private TreeResource FindClosestTree(Vector2 pos, TreeResource[] trees)
    {
        TreeResource best = null;
        float minDist = Mathf.Infinity;
        foreach (var t in trees)
        {
            if (t == null || t.IsDepleted) continue;
            float d = Vector2.SqrMagnitude((Vector2)t.transform.position - pos);
            if (d < minDist) { minDist = d; best = t; }
        }
        return best;
    }

    private GoldMineResource FindClosestFullMine(Vector2 pos, GoldMineResource[] mines)
    {
        GoldMineResource best = null;
        float minDist = Mathf.Infinity;
        foreach (var m in mines)
        {
            if (m == null || !m.IsFull) continue;
            float d = Vector2.SqrMagnitude((Vector2)m.transform.position - pos);
            if (d < minDist) { minDist = d; best = m; }
        }
        return best;
    }

    private Health FindClosestHealth(Vector2 pos, List<Health> targets)
    {
        Health best = null;
        float minDist = Mathf.Infinity;
        foreach (var t in targets)
        {
            if (t == null || t.IsDead) continue;
            float d = Vector2.SqrMagnitude((Vector2)t.transform.position - pos);
            if (d < minDist) { minDist = d; best = t; }
        }
        return best;
    }

    private Health SpawnUnitNear(GameObject prefab, Vector3 center)
    {
        Vector3 offset = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-1.5f, 1.5f), 0f);
        GameObject obj = Instantiate(prefab, center + offset, Quaternion.identity);
        return obj.GetComponent<Health>();
    }

    private void SpawnBuildingNear(GameObject prefab, Vector3 center, float radius)
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            Vector2 rnd = Random.insideUnitCircle.normalized * Random.Range(2.5f, radius);
            Vector3 candidatePos = center + new Vector3(rnd.x, rnd.y, 0f);

            Collider2D overlap = Physics2D.OverlapCircle(candidatePos, 1.1f);
            if (overlap == null || overlap.isTrigger)
            {
                Instantiate(prefab, candidatePos, Quaternion.identity);
                GridPathfinder.Instance?.UpdateWalkableStates();
                return;
            }
        }
    }
}