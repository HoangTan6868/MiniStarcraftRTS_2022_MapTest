using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public enum Team { Player, Enemy }
    public enum EntityType { Building, Warrior, Archer, Pawn }

    [Header("Phe & Phân loại đối tượng")]
    public Team team = Team.Player;
    public EntityType entityType = EntityType.Building;

    [Header("Thông tin hiển thị HUD")]
    public string unitName = "Tên Công Trình";
    public Sprite avatar;

    [Header("Chỉ số Máu & Chiến đấu")]
    public float maxHealth = 100f;
    public float damage = 0f;
    public float armor = 0f;

    [Header("Sức chứa dân số (Chỉ điền cho MainBase = 6, House = 5)")]
    public int densityBonus = 0;

    private float baseMaxHealth;
    private float baseDamage;

    public float CurrentHealth { get; private set; }
    public bool IsDead { get; private set; } = false;

    public event Action<float, float> OnHealthChanged;
    public event Action OnDeath;

    void Awake()
    {
        baseMaxHealth = maxHealth;
        baseDamage = damage;
        CurrentHealth = maxHealth;
    }

    void Start()
    {
        if (team == Team.Player && ResourceManager.Instance != null)
        {
            if (entityType == EntityType.Pawn || entityType == EntityType.Warrior || entityType == EntityType.Archer)
            {
                ResourceManager.Instance.AddDensity(1);
                ApplyUpgradeLevel(ResourceManager.Instance.barracksLevel);
            }
            else if (entityType == EntityType.Building && densityBonus > 0)
            {
                ResourceManager.Instance.AddMaxDensity(densityBonus);
            }
        }
    }

    // Áp dụng chỉ số theo cấp độ Nhà lính (Lv1: 100% | Lv2: 120% | Lv3: 145%)
    public void ApplyUpgradeLevel(int level)
    {
        if (entityType != EntityType.Warrior && entityType != EntityType.Archer) return;

        float multiplier = level <= 1 ? 1f : (level == 2 ? 1.2f : 1.45f);
        float oldMax = maxHealth;

        maxHealth = Mathf.Round(baseMaxHealth * multiplier);
        CurrentHealth = Mathf.Clamp(CurrentHealth + (maxHealth - oldMax), 1f, maxHealth);
        damage = Mathf.Round(baseDamage * multiplier);

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void TakeDamage(float rawDamage)
    {
        if (IsDead) return;

        float finalDamage = Mathf.Max(1f, rawDamage - armor);
        CurrentHealth -= finalDamage;
        CurrentHealth = Mathf.Clamp(CurrentHealth, 0f, maxHealth);

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0f) Die();
    }

    public void Heal(float amount)
    {
        if (IsDead) return;

        CurrentHealth += amount;
        CurrentHealth = Mathf.Clamp(CurrentHealth, 0f, maxHealth);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    private void Die()
    {
        if (IsDead) return;
        IsDead = true;

        if (team == Team.Player && ResourceManager.Instance != null)
        {
            if (entityType == EntityType.Pawn || entityType == EntityType.Warrior || entityType == EntityType.Archer)
                ResourceManager.Instance.AddDensity(-1);
            else if (entityType == EntityType.Building && densityBonus > 0)
                ResourceManager.Instance.AddMaxDensity(-densityBonus);
        }

        OnDeath?.Invoke();
        Destroy(gameObject);
    }
}