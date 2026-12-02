using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDHealthManager : MonoBehaviour
{
    [Header("UI Elements")]
    public GameObject healthUIContainer;
    public Image healthFillImage;
    public Image avatarImage;
    public TextMeshProUGUI nameText;

    private Health currentSelectedUnit;

    void Start()
    {
        DeselectUnit();
    }

    public void SelectUnit(Health unit)
    {
        //Hủy chọn lính
        if (currentSelectedUnit != null)
        {
            currentSelectedUnit.OnHealthChanged -= UpdateHealthUI;
            currentSelectedUnit.OnDeath -= HandleUnitDeath;
        }

        //ẩn Hub
        if (unit == null)
        {
            DeselectUnit();
            return;
        }
        currentSelectedUnit = unit;

        nameText.text = unit.unitName;
        if (unit.avatar != null) 
        {
            avatarImage.sprite = unit.avatar;
        }
        //click trúng lính
        healthUIContainer.SetActive(true);
        avatarImage.gameObject.SetActive(true);
        nameText.gameObject.SetActive(true);
        UpdateHealthUI(currentSelectedUnit.CurrentHealth, currentSelectedUnit.maxHealth);

        //lắng nghe sự thay đổi máu của lính mới
        currentSelectedUnit.OnHealthChanged += UpdateHealthUI;
        currentSelectedUnit.OnDeath += HandleUnitDeath;
    }
    
    public void DeselectUnit()
    {
        if (healthUIContainer != null) healthUIContainer.SetActive(false);
        if (avatarImage != null) avatarImage.gameObject.SetActive(false);
        if (nameText != null) nameText.gameObject.SetActive(false);
        currentSelectedUnit = null;
    }

    private void UpdateHealthUI(float current, float max)
    {
        healthFillImage.fillAmount = current / max;
    }

    private void HandleUnitDeath()
    {
        DeselectUnit();
        
    }
}
