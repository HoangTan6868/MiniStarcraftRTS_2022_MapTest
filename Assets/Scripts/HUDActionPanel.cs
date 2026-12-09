using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDActionPanel : MonoBehaviour
{
    [Header("Các nút bấm ở giữa HUD")]
    public Button pawnButton;
    public Button warriorButton;
    public Button archerButton;
    public Button houseButton;
    public Button upgradeButton;
    public TMP_Text upgradeLevelText;

    [Header("Chi phí xây House (Meat / Wood / Gold)")]
    public Vector3Int houseCost = new Vector3Int(0, 40, 10);

    private BuildingProduction selectedBuilding;
    private UnitSelection selectedPawn;

    void Awake()
    {
        if (pawnButton != null) pawnButton.onClick.AddListener(() => selectedBuilding?.TrainPawn());
        if (warriorButton != null) warriorButton.onClick.AddListener(() => selectedBuilding?.TrainWarrior());
        if (archerButton != null) archerButton.onClick.AddListener(() => selectedBuilding?.TrainArcher());
        if (upgradeButton != null) upgradeButton.onClick.AddListener(() => selectedBuilding?.UpgradeBarracks());

        HideAllActions();
    }

    void Update()
    {
        if (ResourceManager.Instance == null) return;

        // 1. Khi đang chọn MainBase hoặc Barracks
        if (selectedBuilding != null)
        {
            if (pawnButton != null && pawnButton.gameObject.activeSelf)
            {
                var c = selectedBuilding.pawnCost;
                SetButtonState(pawnButton, ResourceManager.Instance.CanAfford(c.x, c.y, c.z, 1));
            }

            if (warriorButton != null && warriorButton.gameObject.activeSelf)
            {
                var c = selectedBuilding.warriorCost;
                SetButtonState(warriorButton, ResourceManager.Instance.CanAfford(c.x, c.y, c.z, 1));
            }

            if (archerButton != null && archerButton.gameObject.activeSelf)
            {
                var c = selectedBuilding.archerCost;
                SetButtonState(archerButton, ResourceManager.Instance.CanAfford(c.x, c.y, c.z, 1));
            }

            if (upgradeButton != null && upgradeButton.gameObject.activeSelf)
            {
                bool notMax = ResourceManager.Instance.barracksLevel < ResourceManager.Instance.maxBarracksLevel;
                var c = selectedBuilding.GetCurrentUpgradeCost();
                bool canUpgrade = notMax && ResourceManager.Instance.CanAfford(c.x, c.y, c.z, 0);

                SetButtonState(upgradeButton, canUpgrade);

                if (upgradeLevelText != null)
                    upgradeLevelText.text = notMax ? $"Up Lv.{ResourceManager.Instance.barracksLevel + 1}" : "MAX";
            }
        }

        // 2. Khi đang chọn Pawn (hiện nút xây House)
        if (selectedPawn != null && houseButton != null && houseButton.gameObject.activeSelf)
        {
            bool canBuildHouse = ResourceManager.Instance.CanAfford(houseCost.x, houseCost.y, houseCost.z, 0);
            SetButtonState(houseButton, canBuildHouse);
        }
    }

    // Tự động chỉnh độ sáng rõ (Alpha = 255) cho cả nút lẫn icon con khi đủ tài nguyên
    private void SetButtonState(Button btn, bool isAvailable)
    {
        if (btn == null) return;

        btn.interactable = isAvailable;

        // 1. Tắt hẳn lớp phủ mờ con tên "Image" khi đủ tài nguyên, bật lại khi thiếu
        Transform overlay = btn.transform.Find("Image");
        if (overlay != null)
        {
            overlay.gameObject.SetActive(!isAvailable);
        }

        // 2. Giữ nguyên màu gốc 100% cho icon (Archer, Warrior, Pawn, House...)
        Image[] images = btn.GetComponentsInChildren<Image>(true);
        foreach (Image img in images)
        {
            if (img.gameObject == btn.gameObject) continue;

            if (img.sprite != null)
            {
                img.color = Color.white;
            }
            else
            {
                // Phòng trường hợp lớp phủ mờ ở nút khác bị đổi tên (vd: "Image (1)")
                img.gameObject.SetActive(!isAvailable);
            }
        }

        // 3. Chỉnh độ rõ của chữ (nếu nút có gắn text cấp độ / giá tiền)
        TMP_Text[] texts = btn.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text txt in texts)
        {
            Color c = txt.color;
            c.a = isAvailable ? 1f : 0.45f;
            txt.color = c;
        }
    }

    public void ShowBuildingActions(BuildingProduction building)
    {
        selectedBuilding = building;
        selectedPawn = null;

        bool isMainBase = building.buildingType == BuildingProduction.BuildingType.MainBase;
        bool isBarracks = building.buildingType == BuildingProduction.BuildingType.Barracks;

        if (pawnButton != null) pawnButton.gameObject.SetActive(isMainBase);
        if (warriorButton != null) warriorButton.gameObject.SetActive(isBarracks);
        if (archerButton != null) archerButton.gameObject.SetActive(isBarracks);
        if (upgradeButton != null) upgradeButton.gameObject.SetActive(isBarracks);
        if (houseButton != null) houseButton.gameObject.SetActive(false);
    }

    public void ShowPawnActions(UnitSelection pawn)
    {
        selectedPawn = pawn;
        selectedBuilding = null;

        if (pawnButton != null) pawnButton.gameObject.SetActive(false);
        if (warriorButton != null) warriorButton.gameObject.SetActive(false);
        if (archerButton != null) archerButton.gameObject.SetActive(false);
        if (upgradeButton != null) upgradeButton.gameObject.SetActive(false);
        if (houseButton != null) houseButton.gameObject.SetActive(true);
    }

    public void HideAllActions()
    {
        selectedBuilding = null;
        selectedPawn = null;

        if (pawnButton != null) pawnButton.gameObject.SetActive(false);
        if (warriorButton != null) warriorButton.gameObject.SetActive(false);
        if (archerButton != null) archerButton.gameObject.SetActive(false);
        if (upgradeButton != null) upgradeButton.gameObject.SetActive(false);
        if (houseButton != null) houseButton.gameObject.SetActive(false);
    }
}