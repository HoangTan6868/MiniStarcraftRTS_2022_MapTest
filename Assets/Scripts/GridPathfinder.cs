using System.Collections.Generic;
using UnityEngine;

public class GridPathfinder : MonoBehaviour
{
    public static GridPathfinder Instance { get; private set; }

    [Header("Vùng bản đồ (Kéo MapBounds vào đây)")]
    public GameObject mapBoundsObject;
    public Vector2 fallbackCenter = Vector2.zero;
    public Vector2 fallbackSize = new Vector2(60f, 40f);

    [Header("Độ mịn lưới & Khoảng cách né tường")]
    public float nodeRadius = 0.2f;          // Ô lưới 0.4 x 0.4 cực mịn cho cầu và khe hẹp
    public float obstacleClearance = 0.30f;  // Khớp chính xác với bán kính chân lính (0.28)
    public float gridRefreshInterval = 1.5f;

    private class Node
    {
        public bool walkable;
        public Vector2 worldPos;
        public int gridX;
        public int gridY;
        public int regionId; // Phân vùng các đảo/bờ sông thông nhau
        public int gCost;
        public int hCost;
        public Node parent;

        public int FCost => gCost + hCost;

        public Node(bool walkable, Vector2 worldPos, int gridX, int gridY)
        {
            this.walkable = walkable;
            this.worldPos = worldPos;
            this.gridX = gridX;
            this.gridY = gridY;
            this.regionId = 0;
        }
    }

    private Node[,] grid;
    private Vector2 gridWorldSize;
    private Vector2 gridOriginCenter;
    private float nodeDiameter;
    private int gridSizeX, gridSizeY;
    private float refreshTimer = 0f;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        BuildGrid();
    }

    void Update()
    {
        if (gridRefreshInterval > 0f)
        {
            refreshTimer += Time.deltaTime;
            if (refreshTimer >= gridRefreshInterval)
            {
                refreshTimer = 0f;
                UpdateWalkableStates();
            }
        }
    }

    public void BuildGrid()
    {
        nodeDiameter = nodeRadius * 2f;

        if (mapBoundsObject != null && mapBoundsObject.TryGetComponent<Collider2D>(out Collider2D boundsCol))
        {
            gridOriginCenter = boundsCol.bounds.center;
            gridWorldSize = boundsCol.bounds.size;
        }
        else
        {
            gridOriginCenter = fallbackCenter;
            gridWorldSize = fallbackSize;
        }

        gridSizeX = Mathf.Max(1, Mathf.RoundToInt(gridWorldSize.x / nodeDiameter));
        gridSizeY = Mathf.Max(1, Mathf.RoundToInt(gridWorldSize.y / nodeDiameter));
        grid = new Node[gridSizeX, gridSizeY];

        Vector2 worldBottomLeft = gridOriginCenter - Vector2.right * (gridWorldSize.x / 2f) - Vector2.up * (gridWorldSize.y / 2f);

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                Vector2 worldPoint = worldBottomLeft
                    + Vector2.right * (x * nodeDiameter + nodeRadius)
                    + Vector2.up * (y * nodeDiameter + nodeRadius);

                grid[x, y] = new Node(IsPositionWalkable(worldPoint), worldPoint, x, y);
            }
        }

        AssignConnectedRegions();
    }

    public void UpdateWalkableStates()
    {
        if (grid == null) return;
        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                grid[x, y].walkable = IsPositionWalkable(grid[x, y].worldPos);
                grid[x, y].regionId = 0;
            }
        }
        AssignConnectedRegions();
    }

    // Đánh số các vùng thông nhau để lính không bao giờ cố đi xuyên qua sông bị chặn
    private void AssignConnectedRegions()
    {
        int currentRegion = 1;
        Queue<Node> queue = new Queue<Node>();

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                Node start = grid[x, y];
                if (!start.walkable || start.regionId != 0) continue;

                start.regionId = currentRegion;
                queue.Enqueue(start);

                while (queue.Count > 0)
                {
                    Node n = queue.Dequeue();
                    foreach (Node neighbor in GetNeighbors(n))
                    {
                        if (neighbor.walkable && neighbor.regionId == 0)
                        {
                            neighbor.regionId = currentRegion;
                            queue.Enqueue(neighbor);
                        }
                    }
                }
                currentRegion++;
            }
        }
    }

    private bool IsPositionWalkable(Vector2 point)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(point, obstacleClearance);
        foreach (Collider2D hit in hits)
        {
            if (hit == null || hit.isTrigger) continue;
            if (mapBoundsObject != null && hit.gameObject == mapBoundsObject) continue;
            if (hit.GetComponentInParent<UnitSelection>() != null || hit.GetComponentInParent<UnitCombat>() != null)
                continue;

            return false;
        }
        return true;
    }

    public Vector2 GetClosestWalkablePoint(Vector2 pos)
    {
        if (grid == null) return pos;
        Node n = GetNearestWalkableNode(NodeFromWorldPoint(pos), -1);
        return n != null ? n.worldPos : pos;
    }

    public List<Vector2> FindPath(Vector2 startPos, Vector2 targetPos)
    {
        List<Vector2> result = new List<Vector2>();
        if (grid == null)
        {
            result.Add(targetPos);
            return result;
        }

        Node startNode = GetNearestWalkableNode(NodeFromWorldPoint(startPos), -1);
        if (startNode == null)
        {
            result.Add(targetPos);
            return result;
        }

        // Tìm điểm đến gần nhất NẰM CÙNG VÙNG THÔNG ĐƯỜNG với vị trí xuất phát
        Node targetNode = GetNearestWalkableNode(NodeFromWorldPoint(targetPos), startNode.regionId);
        if (targetNode == null)
        {
            result.Add(startNode.worldPos);
            return result;
        }

        if (startNode == targetNode)
        {
            result.Add(targetNode.worldPos);
            return result;
        }

        List<Node> openSet = new List<Node>();
        HashSet<Node> closedSet = new HashSet<Node>();
        openSet.Add(startNode);

        while (openSet.Count > 0)
        {
            Node currentNode = openSet[0];
            for (int i = 1; i < openSet.Count; i++)
            {
                if (openSet[i].FCost < currentNode.FCost ||
                   (openSet[i].FCost == currentNode.FCost && openSet[i].hCost < currentNode.hCost))
                {
                    currentNode = openSet[i];
                }
            }

            openSet.Remove(currentNode);
            closedSet.Add(currentNode);

            if (currentNode == targetNode)
            {
                List<Vector2> rawPath = RetracePath(startNode, targetNode, targetPos);
                return SmoothPath(startPos, rawPath);
            }

            foreach (Node neighbor in GetNeighbors(currentNode))
            {
                if (!neighbor.walkable || closedSet.Contains(neighbor)) continue;

                int newCost = currentNode.gCost + GetDistance(currentNode, neighbor);
                if (newCost < neighbor.gCost || !openSet.Contains(neighbor))
                {
                    neighbor.gCost = newCost;
                    neighbor.hCost = GetDistance(neighbor, targetNode);
                    neighbor.parent = currentNode;

                    if (!openSet.Contains(neighbor))
                        openSet.Add(neighbor);
                }
            }
        }

        result.Add(targetNode.worldPos);
        return result;
    }

    private List<Vector2> RetracePath(Node startNode, Node endNode, Vector2 exactTargetPos)
    {
        List<Vector2> path = new List<Vector2>();
        Node current = endNode;

        while (current != startNode)
        {
            path.Add(current.worldPos);
            current = current.parent;
        }
        path.Reverse();

        if (path.Count > 0 && IsPositionWalkable(exactTargetPos))
        {
            path[path.Count - 1] = exactTargetPos;
        }

        return path;
    }

    private List<Vector2> SmoothPath(Vector2 startPos, List<Vector2> rawPath)
    {
        if (rawPath.Count <= 1) return rawPath;

        List<Vector2> smoothed = new List<Vector2>();
        Vector2 currentAnchor = startPos;
        int index = 0;

        while (index < rawPath.Count)
        {
            int furthestVisible = index;
            for (int i = rawPath.Count - 1; i > index; i--)
            {
                if (HasClearLineOfSight(currentAnchor, rawPath[i]))
                {
                    furthestVisible = i;
                    break;
                }
            }

            smoothed.Add(rawPath[furthestVisible]);
            currentAnchor = rawPath[furthestVisible];
            index = furthestVisible + 1;
        }

        return smoothed;
    }

    private bool HasClearLineOfSight(Vector2 from, Vector2 to)
    {
        Vector2 dir = to - from;
        float dist = dir.magnitude;
        if (dist <= 0.05f) return true;

        RaycastHit2D[] hits = Physics2D.CircleCastAll(from, obstacleClearance * 0.9f, dir.normalized, dist);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (mapBoundsObject != null && hit.collider.gameObject == mapBoundsObject) continue;
            if (hit.collider.GetComponentInParent<UnitSelection>() != null || hit.collider.GetComponentInParent<UnitCombat>() != null)
                continue;

            return false;
        }
        return true;
    }

    private Node NodeFromWorldPoint(Vector2 worldPosition)
    {
        float percentX = Mathf.Clamp01((worldPosition.x - (gridOriginCenter.x - gridWorldSize.x / 2f)) / gridWorldSize.x);
        float percentY = Mathf.Clamp01((worldPosition.y - (gridOriginCenter.y - gridWorldSize.y / 2f)) / gridWorldSize.y);

        int x = Mathf.Clamp(Mathf.RoundToInt((gridSizeX - 1) * percentX), 0, gridSizeX - 1);
        int y = Mathf.Clamp(Mathf.RoundToInt((gridSizeY - 1) * percentY), 0, gridSizeY - 1);
        return grid[x, y];
    }

    private Node GetNearestWalkableNode(Node origin, int requiredRegionId)
    {
        if (origin == null) return null;
        if (origin.walkable && (requiredRegionId < 0 || origin.regionId == requiredRegionId))
            return origin;

        int maxSearchRadius = Mathf.Max(gridSizeX, gridSizeY);
        for (int radius = 1; radius <= maxSearchRadius; radius++)
        {
            Node bestNode = null;
            float bestDist = Mathf.Infinity;

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (Mathf.Abs(dx) != radius && Mathf.Abs(dy) != radius) continue;

                    int checkX = origin.gridX + dx;
                    int checkY = origin.gridY + dy;

                    if (checkX >= 0 && checkX < gridSizeX && checkY >= 0 && checkY < gridSizeY)
                    {
                        Node candidate = grid[checkX, checkY];
                        if (candidate.walkable && (requiredRegionId < 0 || candidate.regionId == requiredRegionId))
                        {
                            float d = Vector2.SqrMagnitude(candidate.worldPos - origin.worldPos);
                            if (d < bestDist)
                            {
                                bestDist = d;
                                bestNode = candidate;
                            }
                        }
                    }
                }
            }

            if (bestNode != null) return bestNode;
        }
        return origin;
    }

    private List<Node> GetNeighbors(Node node)
    {
        List<Node> neighbors = new List<Node>();

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0) continue;

                int checkX = node.gridX + x;
                int checkY = node.gridY + y;

                if (checkX >= 0 && checkX < gridSizeX && checkY >= 0 && checkY < gridSizeY)
                {
                    if (x != 0 && y != 0)
                    {
                        if (!grid[node.gridX + x, node.gridY].walkable || !grid[node.gridX, node.gridY + y].walkable)
                            continue;
                    }
                    neighbors.Add(grid[checkX, checkY]);
                }
            }
        }
        return neighbors;
    }

    private int GetDistance(Node a, Node b)
    {
        int dstX = Mathf.Abs(a.gridX - b.gridX);
        int dstY = Mathf.Abs(a.gridY - b.gridY);
        return dstX > dstY
            ? 14 * dstY + 10 * (dstX - dstY)
            : 14 * dstX + 10 * (dstY - dstX);
    }

    void OnDrawGizmosSelected()
    {
        if (grid == null) return;
        foreach (Node n in grid)
        {
            Gizmos.color = n.walkable ? new Color(0f, 1f, 0f, 0.12f) : new Color(1f, 0f, 0f, 0.35f);
            Gizmos.DrawCube(n.worldPos, Vector3.one * (nodeDiameter * 0.85f));
        }
    }
}