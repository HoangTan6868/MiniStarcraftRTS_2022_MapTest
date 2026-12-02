using System.Collections;
using UnityEngine;
using TMPro;

public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance { get; private set; }

    [Header("Số lượng tài nguyên hiện có")]
    public int wood = 0;
    public int gold = 0;
    public int meat = 0;

    [Header("Cấu hình tự động tăng Meat")]
    public int meatGainAmount = 5;       // Lượng thịt cộng thêm mỗi lần
    public float meatGainInterval = 20f; // Chu kỳ thời gian (20 giây)

    [Header("UI Hiển thị (TextMeshPro)")]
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
        // Bắt đầu vòng lặp tự động cộng Meat mỗi 20 giây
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

    public void AddWood(int amount)
    {
        wood += amount;
        UpdateUI();
        Debug.Log($"Đã thu hoạch +{amount} Gỗ. Tổng Gỗ: {wood}");
    }

    public void AddGold(int amount)
    {
        gold += amount;
        UpdateUI();
        Debug.Log($"Đã nhặt +{amount} Vàng. Tổng Vàng: {gold}");
    }

    public void AddMeat(int amount)
    {
        meat += amount;
        UpdateUI();
        Debug.Log($"Tự động nhận +{amount} Thịt. Tổng Thịt: {meat}");
    }

    private void UpdateUI()
    {
        if (woodText != null) woodText.text = wood.ToString();
        if (goldText != null) goldText.text = gold.ToString();
        if (meatText != null) meatText.text = meat.ToString();
    }
}