using System.Collections;
using UnityEngine;
using TMPro;

public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance { get; private set; }

    [Header("Tài nguyên hiện có")]
    public int wood = 50;
    public int gold = 30;
    public int meat = 50;

    [Header("Dân số (Density) & Nâng cấp")]
    public int currentDensity = 0;
    public int maxDensity = 0; // Tự động cộng từ MainBase (+6) và House (+5)
    public int barracksLevel = 1;
    public int maxBarracksLevel = 3;

    [Header("Tự động tăng Meat")]
    public int meatGainAmount = 5;
    public float meatGainInterval = 10f; // 10 giây cộng 5 thịt để nhịp trận đấu vừa phải

    [Header("UI Hiển thị (TextMeshPro)")]
    public TMP_Text densityText;
    public TMP_Text woodText;
    public TMP_Text goldText;
    public TMP_Text meatText;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        UpdateUI();
        StartCoroutine(AutoGenerateMeatRoutine());
    }

    private IEnumerator AutoGenerateMeatRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(meatGainInterval);
            AddMeat(meatGainAmount);
        }
    }

    public void AddWood(int amount) { wood += amount; UpdateUI(); }
    public void AddGold(int amount) { gold += amount; UpdateUI(); }
    public void AddMeat(int amount) { meat += amount; UpdateUI(); }

    public void AddDensity(int amount)
    {
        currentDensity = Mathf.Max(0, currentDensity + amount);
        UpdateUI();
    }

    public void AddMaxDensity(int amount)
    {
        maxDensity = Mathf.Max(0, maxDensity + amount);
        UpdateUI();
    }

    public bool CanAfford(int meatCost, int woodCost, int goldCost, int densityCost = 0)
    {
        bool enoughResources = meat >= meatCost && wood >= woodCost && gold >= goldCost;
        bool enoughSpace = (densityCost <= 0) || (currentDensity + densityCost <= maxDensity);
        return enoughResources && enoughSpace;
    }

    public bool TrySpend(int meatCost, int woodCost, int goldCost, int densityCost = 0)
    {
        if (!CanAfford(meatCost, woodCost, goldCost, densityCost))
            return false;

        meat -= meatCost;
        wood -= woodCost;
        gold -= goldCost;
        UpdateUI();
        return true;
    }

    public void UpgradeBarracksLevel()
    {
        if (barracksLevel < maxBarracksLevel)
        {
            barracksLevel++;
        }
    }

    public void UpdateUI()
    {
        if (densityText != null) densityText.text = $"{currentDensity}/{maxDensity}";
        if (woodText != null) woodText.text = wood.ToString();
        if (goldText != null) goldText.text = gold.ToString();
        if (meatText != null) meatText.text = meat.ToString();
    }
}