using UnityEngine;

[RequireComponent(typeof(Health))]
public class BuildingProduction : MonoBehaviour
{
    public enum BuildingType { MainBase, Barracks }

    [Header("Loại công trình")]
    public BuildingType buildingType = BuildingType.Barracks;

    [Header("Prefab Lính & Điểm xuất quân")]
    public GameObject pawnPrefab;
    public GameObject warriorPrefab;
    public GameObject archerPrefab;
    public Transform spawnPoint;

    [Header("Chi phí cân bằng (Meat / Wood / Gold)")]
    public Vector3Int pawnCost = new Vector3Int(25, 0, 0);
    public Vector3Int warriorCost = new Vector3Int(40, 10, 20);
    public Vector3Int archerCost = new Vector3Int(35, 30, 15);
    public Vector3Int upgradeLv2Cost = new Vector3Int(0, 100, 80);
    public Vector3Int upgradeLv3Cost = new Vector3Int(0, 180, 150);

    private Health buildingHealth;

    void Awake()
    {
        buildingHealth = GetComponent<Health>();
    }

    public Vector3Int GetCurrentUpgradeCost()
    {
        int lv = ResourceManager.Instance != null ? ResourceManager.Instance.barracksLevel : 1;
        return lv == 1 ? upgradeLv2Cost : upgradeLv3Cost;
    }

    public void TrainPawn()
    {
        if (buildingType != BuildingType.MainBase || pawnPrefab == null) return;
        if (ResourceManager.Instance.TrySpend(pawnCost.x, pawnCost.y, pawnCost.z, 1))
        {
            SpawnUnit(pawnPrefab);
        }
    }

    public void TrainWarrior()
    {
        if (buildingType != BuildingType.Barracks || warriorPrefab == null) return;
        if (ResourceManager.Instance.TrySpend(warriorCost.x, warriorCost.y, warriorCost.z, 1))
        {
            SpawnUnit(warriorPrefab);
        }
    }

    public void TrainArcher()
    {
        if (buildingType != BuildingType.Barracks || archerPrefab == null) return;
        if (ResourceManager.Instance.TrySpend(archerCost.x, archerCost.y, archerCost.z, 1))
        {
            SpawnUnit(archerPrefab);
        }
    }

    public void UpgradeBarracks()
    {
        if (buildingType != BuildingType.Barracks || ResourceManager.Instance == null) return;
        if (ResourceManager.Instance.barracksLevel >= ResourceManager.Instance.maxBarracksLevel) return;

        Vector3Int cost = GetCurrentUpgradeCost();
        if (ResourceManager.Instance.TrySpend(cost.x, cost.y, cost.z, 0))
        {
            ResourceManager.Instance.UpgradeBarracksLevel();
            int newLevel = ResourceManager.Instance.barracksLevel;

            // Nâng cấp chỉ số toàn bộ Warrior và Archer hiện có của Player trên map
            Health[] allUnits = FindObjectsByType<Health>(FindObjectsSortMode.None);
            foreach (Health unit in allUnits)
            {
                if (unit.team == Health.Team.Player && !unit.IsDead)
                {
                    unit.ApplyUpgradeLevel(newLevel);
                }
            }
            Debug.Log($"Đã nâng cấp Nhà lính lên Cấp {newLevel}!");
        }
    }

    private void SpawnUnit(GameObject prefab)
    {
        Vector3 basePos = spawnPoint != null ? spawnPoint.position : (transform.position + Vector3.down * 1.5f);
        Vector3 offset = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.2f, 0.2f), 0f);
        Instantiate(prefab, basePos + offset, Quaternion.identity);
    }
}