using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public enum Team
    {
        Player, // Phe người chơi
        Enemy   // Phe đối thủ
    }

    public enum EntityType
    {
        Building,
        Warrior,
        Archer,
        Pawn
    }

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

    public float CurrentHealth { get; private set; }
    public bool IsDead { get; private set; } = false;

    public event Action<float, float> OnHealthChanged;
    public event Action OnDeath;

    void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public void TakeDamage(float rawDamage)
    {
        if (IsDead) return;

        float finalDamage = Mathf.Max(1f, rawDamage - armor);

        CurrentHealth -= finalDamage;
        CurrentHealth = Mathf.Clamp(CurrentHealth, 0f, maxHealth);

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0f)
        {
            Die();
        }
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

        OnDeath?.Invoke();
        Destroy(gameObject);
    }
}