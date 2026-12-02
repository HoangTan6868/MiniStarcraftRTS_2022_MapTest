using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class TreeResource : MonoBehaviour
{
    [Header("Chỉ số Cây")]
    public int maxHealth = 5;
    private int currentHealth;
    public int woodReward = 5;
    public float respawnTime = 20f;

    [Header("Hiển thị")]
    public Sprite healthyTreeSprite;
    public Sprite stumpSprite;

    private SpriteRenderer spriteRenderer;
    private Collider2D treeCollider;
    private Animator treeAnimator;

    public bool IsDepleted { get; private set; } = false;

    void Awake()
    {
        // Tìm cả ở object hiện tại lẫn object con (nếu có)
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        treeCollider = GetComponent<Collider2D>();
        treeAnimator = GetComponentInChildren<Animator>();
    }

    void OnEnable()
    {
        ResetTree();
    }

    public bool TakeChopDamage(int damage)
    {
        if (IsDepleted) return true;

        currentHealth -= damage;

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            IsDepleted = true;

            if (ResourceManager.Instance != null)
            {
                ResourceManager.Instance.AddWood(woodReward);
            }

            StartCoroutine(RespawnRoutine());
            return true;
        }

        return false;
    }

    private IEnumerator RespawnRoutine()
    {
        treeCollider.enabled = false;

        // Tắt Animator để không bị ghi đè lại sprite cây xanh
        if (treeAnimator != null)
        {
            treeAnimator.enabled = false;
        }

        if (spriteRenderer != null)
        {
            if (stumpSprite != null)
            {
                spriteRenderer.enabled = true;
                spriteRenderer.sprite = stumpSprite;
            }
            else
            {
                Debug.LogWarning($"[TreeResource] Cây '{gameObject.name}' chưa được gán Stump Sprite trong Prefab!");
                spriteRenderer.enabled = false;
            }
        }

        yield return new WaitForSeconds(respawnTime);

        ResetTree();
    }

    private void ResetTree()
    {
        currentHealth = maxHealth;
        IsDepleted = false;
        treeCollider.enabled = true;

        // Bật lại Animator khi cây mọc lại
        if (treeAnimator != null)
        {
            treeAnimator.enabled = true;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            if (healthyTreeSprite != null)
            {
                spriteRenderer.sprite = healthyTreeSprite;
            }
        }
    }
}