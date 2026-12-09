using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class TreeSpawner : MonoBehaviour
{
    [Header("Cấu hình Spawn Cây")]
    public GameObject treePrefab;
    
    [Tooltip("Số lượng cây muốn tạo ra trong vùng này")]
    public int treeCount = 15;

    [Tooltip("Khoảng cách tối thiểu giữa 2 cây để không mọc đè lên nhau")]
    public float minDistanceBetweenTrees = 1.5f;

    private BoxCollider2D spawnArea;
    private List<Vector2> spawnedPositions = new List<Vector2>();

    void Awake()
    {
        spawnArea = GetComponent<BoxCollider2D>();
        spawnArea.isTrigger = true; // Bắt buộc bật Is Trigger để không chặn lính đi vào rừng
    }

    void Start()
    {
        SpawnTreesInArea();
    }

    public void SpawnTreesInArea()
    {
        if (treePrefab == null || spawnArea == null) return;

        spawnedPositions.Clear();
        Bounds bounds = spawnArea.bounds;

        int spawned = 0;
        int maxAttempts = treeCount * 20;
        int attempts = 0;

        while (spawned < treeCount && attempts < maxAttempts)
        {
            attempts++;

            // Lấy tọa độ X, Y ngẫu nhiên bên trong khung BoxCollider2D của Empty Object
            float randomX = Random.Range(bounds.min.x, bounds.max.x);
            float randomY = Random.Range(bounds.min.y, bounds.max.y);
            Vector2 candidatePos = new Vector2(randomX, randomY);

            // Kiểm tra xem vị trí này có bị quá gần cây nào đã mọc chưa
            if (IsValidPosition(candidatePos))
            {
                Instantiate(treePrefab, new Vector3(candidatePos.x, candidatePos.y, 0f), Quaternion.identity, transform);
                spawnedPositions.Add(candidatePos);
                spawned++;
            }
        }
    }

    private bool IsValidPosition(Vector2 pos)
    {
        foreach (Vector2 existingPos in spawnedPositions)
        {
            if (Vector2.Distance(pos, existingPos) < minDistanceBetweenTrees)
            {
                return false;
            }
        }
        return true;
    }

    // Vẽ khung màu xanh lá nhạt trong cửa sổ Scene để dễ căn chỉnh vùng rừng
    void OnDrawGizmosSelected()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col != null)
        {
            Gizmos.color = new Color(0f, 1f, 0f, 0.25f);
            Gizmos.DrawCube(col.bounds.center, col.bounds.size);
        }
    }
}