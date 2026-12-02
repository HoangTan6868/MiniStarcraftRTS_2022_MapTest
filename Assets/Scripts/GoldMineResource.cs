using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class GoldMineResource : MonoBehaviour
{
    [Header("Thời gian & Phần thưởng")]
    public float timeToFull = 60f;
    public int goldReward = 20;

    [Header("Asset chuyển đổi trạng thái")]
    public Sprite emptyOrMiningSprite;
    public Sprite fullGoldSprite;

    private SpriteRenderer spriteRenderer;
    private float currentTimer = 0f;

    public bool IsFull { get; private set; } = false;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        SetEmptyState();
    }

    void Update()
    {
        if (!IsFull)
        {
            currentTimer += Time.deltaTime;
            if (currentTimer >= timeToFull)
            {
                currentTimer = timeToFull;
                SetFullState();
            }
        }
    }

    private void SetFullState()
    {
        IsFull = true;
        if (fullGoldSprite != null)
        {
            spriteRenderer.sprite = fullGoldSprite;
        }
    }

    private void SetEmptyState()
    {
        IsFull = false;
        currentTimer = 0f;
        if (emptyOrMiningSprite != null)
        {
            spriteRenderer.sprite = emptyOrMiningSprite;
        }
    }

    // Được gọi khi Pawn tới nhặt vàng
    public bool CollectGold()
    {
        if (!IsFull) return false;

        if (ResourceManager.Instance != null)
        {
            ResourceManager.Instance.AddGold(goldReward);
        }

        SetEmptyState();
        return true;
    }
}