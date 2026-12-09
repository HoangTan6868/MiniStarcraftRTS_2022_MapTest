using UnityEngine;

public class PawnSpawner : MonoBehaviour
{
    [Header("Cấu hình Spawn Pawn đầu game")]
    public GameObject pawnPrefab;
    
    [Tooltip("Số lượng Pawn tự động tạo ra khi bắt đầu game")]
    public int startingPawnCount = 3;

    [Tooltip("Vị trí xuất hiện (để trống sẽ lấy vị trí ngay bên dưới đối tượng gắn script này)")]
    public Transform spawnPoint;

    [Tooltip("Khoảng cách dàn hàng giữa các Pawn để không đè lên nhau")]
    public float unitSpacing = 1.0f;

    void Start()
    {
        SpawnStartingPawns();
    }

    public void SpawnStartingPawns()
    {
        if (pawnPrefab == null)
        {
            Debug.LogWarning("[PawnSpawner] Chưa gán Pawn Prefab!");
            return;
        }

        Vector3 basePos = spawnPoint != null 
            ? spawnPoint.position 
            : transform.position + new Vector3(0f, -1.5f, 0f);

        for (int i = 0; i < startingPawnCount; i++)
        {
            float offsetX = (i - (startingPawnCount - 1) / 2f) * unitSpacing;
            Vector3 spawnPos = new Vector3(basePos.x + offsetX, basePos.y, 0f);

            Instantiate(pawnPrefab, spawnPos, Quaternion.identity);
        }
    }
}