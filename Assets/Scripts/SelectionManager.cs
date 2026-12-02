using UnityEngine;
using System.Collections.Generic;

public class SelectionManager : MonoBehaviour
{
    private List<UnitSelection> selectedUnits = new List<UnitSelection>();

    private Vector3 dragStart;
    private Vector3 dragEnd;
    private bool isDragging = false;

    public float dragThreshold = 10f;
    public float unitSpacing = 1f;
    public HUDHealthManager hudHealthManager;

    void Update()
    {
        // Bat dau nhan chuot trai
        if (Input.GetMouseButtonDown(0))
        {
            dragStart = Input.mousePosition;
            dragEnd = dragStart;
            isDragging = false;
        }

        // Giu va keo chuot trai
        if (Input.GetMouseButton(0))
        {
            dragEnd = Input.mousePosition;

            if (Vector3.Distance(dragStart, dragEnd) > dragThreshold)
            {
                isDragging = true;
            }
        }

        // Tha chuot trai
        if (Input.GetMouseButtonUp(0))
        {
            if (isDragging)
            {
                SelectUnitsInBox(dragStart, Input.mousePosition);
            }
            else
            {
                SelectSingleUnit(Input.mousePosition);
            }

            isDragging = false;
        }

        // Chuot phai: ra lenh di chuyen hoac khai thac tai nguyen
        if (Input.GetMouseButtonDown(1))
        {
            HandleRightClickCommand();
        }
    }

    // Chon mot linh bang chuot trai
    void SelectSingleUnit(Vector3 mousePosition)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 worldPos = cam.ScreenToWorldPoint(mousePosition);
        Vector2 point2D = new Vector2(worldPos.x, worldPos.y);

        Collider2D[] hits = Physics2D.OverlapPointAll(point2D);
        UnitSelection clickedUnit = null;
        Health clickedHealth = null;

        foreach (Collider2D hit in hits)
        {
            // Bỏ qua vòng tròn Trigger tầm bắn của Tower để không click nhầm khi chọn lính bên trong
            if (hit.isTrigger && hit.GetComponent<DefenseTower>() != null)
                continue;

            if (clickedUnit == null)
                clickedUnit = hit.GetComponentInParent<UnitSelection>();

            if (clickedHealth == null)
                clickedHealth = hit.GetComponentInParent<Health>();
        }

        // Ưu tiên lấy Health của chính con lính vừa click trúng
        if (clickedUnit != null)
        {
            Health unitHealth = clickedUnit.GetComponent<Health>();
            if (unitHealth != null) clickedHealth = unitHealth;
        }

        bool wasOnlySelected = clickedUnit != null
            && selectedUnits.Count == 1
            && selectedUnits.Contains(clickedUnit);

        ClearSelection();

        if (clickedUnit != null && !wasOnlySelected)
        {
            AddUnit(clickedUnit);
        }

        // Cập nhật HUD cho cả Lính lẫn Công trình
        if (hudHealthManager != null)
        {
            if (clickedHealth != null && !wasOnlySelected)
                hudHealthManager.SelectUnit(clickedHealth);
            else
                hudHealthManager.DeselectUnit();
        }
    }

    // Chon nhieu linh trong khung keo chuot
    void SelectUnitsInBox(Vector3 start, Vector3 end)
    {
        ClearSelection();

        Rect selectionRect = GetScreenRect(start, end);

        Camera cam = Camera.main;
        if (cam == null) return;

        UnitSelection[] allUnits = FindObjectsByType<UnitSelection>(FindObjectsSortMode.None);

        foreach (UnitSelection unit in allUnits)
        {
            Vector3 screenPos = cam.WorldToScreenPoint(unit.transform.position);

            if (screenPos.z > 0 && selectionRect.Contains(new Vector2(screenPos.x, screenPos.y)))
            {
                AddUnit(unit);
            }
        }

        // Hiển thị thông tin con lính đầu tiên trong nhóm lên HUD
        if (hudHealthManager != null)
        {
            if (selectedUnits.Count > 0)
                hudHealthManager.SelectUnit(selectedUnits[0].GetComponent<Health>());
            else
                hudHealthManager.DeselectUnit();
        }
    }

    void HandleRightClickCommand()
    {
        if (selectedUnits.Count == 0) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 point2D = new Vector2(mouseWorld.x, mouseWorld.y);

        Collider2D[] hits = Physics2D.OverlapPointAll(point2D);
        TreeResource clickedTree = null;
        GoldMineResource clickedMine = null;
        Health clickedEnemy = null;

        foreach (Collider2D hit in hits)
        {
            // Bỏ qua Trigger tầm bắn của Tower
            if (hit.isTrigger && hit.GetComponent<DefenseTower>() != null)
                continue;

            if (clickedTree == null)
                clickedTree = hit.GetComponent<TreeResource>();

            if (clickedMine == null)
                clickedMine = hit.GetComponent<GoldMineResource>();

            if (clickedEnemy == null)
            {
                Health h = hit.GetComponentInParent<Health>();
                if (h != null && !h.IsDead && h.team == Health.Team.Enemy)
                {
                    clickedEnemy = h;
                }
            }
        }

        // Trường hợp 1: Chuột phải vào kẻ địch -> Ra lệnh tấn công
        if (clickedEnemy != null)
        {
            foreach (UnitSelection unit in selectedUnits)
            {
                if (unit == null) continue;

                UnitCombat combat = unit.GetComponent<UnitCombat>();
                if (combat != null)
                {
                    combat.CommandAttackTarget(clickedEnemy);
                }
                else
                {
                    // Pawn không có UnitCombat sẽ di chuyển tới gần
                    unit.MoveTo(clickedEnemy.transform.position);
                }
            }
            return;
        }

        // Trường hợp 2: Bấm trúng Cây còn sống
        if (clickedTree != null && !clickedTree.IsDepleted)
        {
            foreach (UnitSelection unit in selectedUnits)
            {
                if (unit == null) continue;
                unit.GetComponent<UnitCombat>()?.ClearCombatTarget();

                if (unit.unitRole == UnitSelection.UnitRole.Pawn)
                    unit.CommandChopTree(clickedTree);
                else
                    unit.MoveTo(clickedTree.transform.position);
            }
            return;
        }

        // Trường hợp 3: Bấm trúng Mỏ vàng đã đầy
        if (clickedMine != null && clickedMine.IsFull)
        {
            foreach (UnitSelection unit in selectedUnits)
            {
                if (unit == null) continue;
                unit.GetComponent<UnitCombat>()?.ClearCombatTarget();

                if (unit.unitRole == UnitSelection.UnitRole.Pawn)
                    unit.CommandCollectGold(clickedMine);
                else
                    unit.MoveTo(clickedMine.transform.position);
            }
            return;
        }

        // Trường hợp 4: Bấm xuống đất trống -> Hủy mục tiêu chiến đấu và dàn hàng di chuyển
        for (int i = 0; i < selectedUnits.Count; i++)
        {
            UnitSelection unit = selectedUnits[i];
            if (unit == null) continue;

            unit.GetComponent<UnitCombat>()?.ClearCombatTarget();

            float offsetX = (i - (selectedUnits.Count - 1) / 2f) * unitSpacing;
            Vector3 destination = new Vector3(
                mouseWorld.x + offsetX,
                mouseWorld.y,
                unit.transform.position.z
            );

            unit.MoveTo(destination);
        }
    }

    void AddUnit(UnitSelection unit)
    {
        if (unit == null || selectedUnits.Contains(unit))
            return;

        selectedUnits.Add(unit);
        unit.SetSelected(true);
    }

    void ClearSelection()
    {
        foreach (UnitSelection unit in selectedUnits)
        {
            if (unit != null)
            {
                unit.SetSelected(false);
            }
        }

        selectedUnits.Clear();
    }

    Rect GetScreenRect(Vector3 start, Vector3 end)
    {
        return Rect.MinMaxRect(
            Mathf.Min(start.x, end.x),
            Mathf.Min(start.y, end.y),
            Mathf.Max(start.x, end.x),
            Mathf.Max(start.y, end.y)
        );
    }

    // Ve khung chon mau xanh trong Game
    void OnGUI()
    {
        if (!isDragging) return;

        Vector3 current = Input.mousePosition;

        float x = Mathf.Min(dragStart.x, current.x);
        float y = Screen.height - Mathf.Max(dragStart.y, current.y);

        float width = Mathf.Abs(current.x - dragStart.x);
        float height = Mathf.Abs(current.y - dragStart.y);

        Rect rect = new Rect(x, y, width, height);

        Color oldColor = GUI.color;

        GUI.color = new Color(0.2f, 1f, 0.5f, 0.15f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);

        GUI.color = new Color(0.2f, 1f, 0.5f, 0.95f);

        GUI.DrawTexture(new Rect(x, y, width, 2), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x, y + height - 2, width, 2), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x, y, 2, height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x + width - 2, y, 2, height), Texture2D.whiteTexture);

        GUI.color = oldColor;
    }
}