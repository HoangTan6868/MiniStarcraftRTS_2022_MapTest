using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MatchManager : MonoBehaviour
{
    public static MatchManager Instance { get; private set; }

    [Header("Nhà chính 2 phe (Kéo MainBase và MainBase (1) vào đây)")]
    public Health playerMainBase;
    public Health enemyMainBase;

    [Header("Giao diện kết thúc trận (UI Panel)")]
    public GameObject endGamePanel;
    public TMP_Text resultTitleText;
    public TMP_Text resultDetailText;

    private bool hasPlayerBase = false;
    private bool hasEnemyBase = false;
    private bool matchInitialized = false;
    private bool isMatchOver = false;
    private float checkTimer = 0f;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        Time.timeScale = 1f;
        if (endGamePanel != null) endGamePanel.SetActive(false);

        // Tự động tìm MainBase theo tên trên Hierarchy nếu chưa kéo tay vào Inspector
        if (playerMainBase == null)
        {
            GameObject pBaseObj = GameObject.Find("MainBase");
            if (pBaseObj != null) playerMainBase = pBaseObj.GetComponent<Health>();
        }

        if (enemyMainBase == null)
        {
            GameObject eBaseObj = GameObject.Find("MainBase (1)");
            if (eBaseObj != null) enemyMainBase = eBaseObj.GetComponent<Health>();
        }

        hasPlayerBase = playerMainBase != null;
        hasEnemyBase = enemyMainBase != null;
    }

    void Update()
    {
        if (isMatchOver) return;

        checkTimer += Time.deltaTime;
        if (checkTimer < 0.25f) return;
        checkTimer = 0f;

        EvaluateMatchState();
    }

    private void EvaluateMatchState()
    {
        // 1. Điều kiện ưu tiên: Nhà chính của phe nào vỡ là phe đó thua ngay lập tức
        if (hasEnemyBase && (enemyMainBase == null || enemyMainBase.IsDead))
        {
            EndMatch(true, "Nhà chính của đối thủ đã bị phá hủy!");
            return;
        }

        if (hasPlayerBase && (playerMainBase == null || playerMainBase.IsDead))
        {
            EndMatch(false, "Nhà chính của bạn đã bị phá hủy!");
            return;
        }

        // 2. Điều kiện dự phòng: Quét sạch toàn bộ quân và công trình đối phương
        Health[] allEntities = FindObjectsByType<Health>(FindObjectsSortMode.None);
        int playerAliveCount = 0;
        int enemyAliveCount = 0;

        foreach (Health entity in allEntities)
        {
            if (entity == null || entity.IsDead) continue;

            if (entity.team == Health.Team.Player)
                playerAliveCount++;
            else if (entity.team == Health.Team.Enemy)
                enemyAliveCount++;
        }

        if (!matchInitialized)
        {
            if (playerAliveCount > 0 && enemyAliveCount > 0)
                matchInitialized = true;
            return;
        }

        if (enemyAliveCount == 0)
        {
            EndMatch(true, "Bạn đã tiêu diệt toàn bộ lực lượng của đối thủ!");
        }
        else if (playerAliveCount == 0)
        {
            EndMatch(false, "Toàn bộ lực lượng của bạn đã bị tiêu diệt!");
        }
    }

    private void EndMatch(bool playerWon, string detailMessage)
    {
        isMatchOver = true;
        Time.timeScale = 0f;

        if (endGamePanel != null) endGamePanel.SetActive(true);

        if (resultTitleText != null)
        {
            resultTitleText.text = playerWon ? "VICTORY!" : "DEFEAT!";
            resultTitleText.color = playerWon ? new Color(1f, 0.85f, 0.2f) : new Color(0.95f, 0.25f, 0.25f);
        }

        if (resultDetailText != null)
        {
            resultDetailText.text = detailMessage;
        }
    }

    public void RestartMatch()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}