using UnityEngine;
using UnityEngine.EventSystems;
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
    public HUDActionPanel hudActionPanel;

    void Update()
    {
        // Bỏ qua nếu đang click chuột lên các nút bấm UI trên HUD
        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            dragStart = Input.mousePosition;
            dragEnd = dragStart;
            isDragging = false;
        }

        if (Input.GetMouseButton(0) && dragStart != Vector3.zero)
        {
            dragEnd = Input.mousePosition;
            if (Vector3.Distance(dragStart, dragEnd) > dragThreshold)
                isDragging = true;
        }

        if (Input.GetMouseButtonUp(0) && dragStart != Vector3.zero)
        {
            if (isDragging) SelectUnitsInBox(dragStart, Input.mousePosition);
            else SelectSingleUnit(Input.mousePosition);

            isDragging = false;
            dragStart = Vector3.zero;
        }

        if (Input.GetMouseButtonDown(1))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            HandleRightClickCommand();
        }
    }

    void SelectSingleUnit(Vector3 mousePosition)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 worldPos = cam.ScreenToWorldPoint(mousePosition);
        Collider2D[] hits = Physics2D.OverlapPointAll(new Vector2(worldPos.x, worldPos.y));

        UnitSelection clickedUnit = null;
        Health clickedHealth = null;

        foreach (Collider2D hit in hits)
        {
            if (hit.isTrigger && hit.GetComponent<DefenseTower>() != null) continue;

            if (clickedUnit == null)
            {
                UnitSelection candidate = hit.GetComponentInParent<UnitSelection>();
                Health candidateHealth = candidate != null ? candidate.GetComponent<Health>() : null;
                if (candidate != null && (candidateHealth == null || candidateHealth.team == Health.Team.Player))
                {
                    clickedUnit = candidate;
                }
            }
            if (clickedHealth == null) clickedHealth = hit.GetComponentInParent<Health>();
        }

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

        if (hudHealthManager != null)
        {
            if (clickedHealth != null && !wasOnlySelected) hudHealthManager.SelectUnit(clickedHealth);
            else hudHealthManager.DeselectUnit();
        }

        // Cập nhật bảng nút bấm ở giữa HUD
        UpdateActionPanel(clickedHealth, wasOnlySelected);
    }

    void SelectUnitsInBox(Vector3 start, Vector3 end)
    {
        ClearSelection();
        Rect selectionRect = GetScreenRect(start, end);
        Camera cam = Camera.main;
        if (cam == null) return;

        UnitSelection[] allUnits = FindObjectsByType<UnitSelection>(FindObjectsSortMode.None);
        foreach (UnitSelection unit in allUnits)
        {
            Health unitHealth = unit.GetComponent<Health>();
            if (unitHealth != null && unitHealth.team != Health.Team.Player) continue;

            Vector3 screenPos = cam.WorldToScreenPoint(unit.transform.position);
            if (screenPos.z > 0 && selectionRect.Contains(new Vector2(screenPos.x, screenPos.y)))
            {
                AddUnit(unit);
            }
        }

        if (hudHealthManager != null)
        {
            if (selectedUnits.Count > 0) hudHealthManager.SelectUnit(selectedUnits[0].GetComponent<Health>());
            else hudHealthManager.DeselectUnit();
        }

        UpdateActionPanel(null, false);
    }

    private void UpdateActionPanel(Health clickedHealth, bool wasOnlySelected)
    {
        if (hudActionPanel == null) return;

        // Nếu đang chọn nhóm lính có Pawn -> hiện nút xây nhà
        UnitSelection selectedPawn = selectedUnits.Find(u => u != null && u.unitRole == UnitSelection.UnitRole.Pawn);
        if (selectedPawn != null)
        {
            hudActionPanel.ShowPawnActions(selectedPawn);
            return;
        }

        // Nếu click vào Công trình của Player -> hiện nút đẻ quân / nâng cấp
        if (selectedUnits.Count == 0 && clickedHealth != null && !wasOnlySelected && clickedHealth.team == Health.Team.Player)
        {
            BuildingProduction building = clickedHealth.GetComponent<BuildingProduction>();
            if (building != null)
            {
                hudActionPanel.ShowBuildingActions(building);
                return;
            }
        }

        hudActionPanel.HideAllActions();
    }

    void HandleRightClickCommand()
    {
        if (selectedUnits.Count == 0) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
        Collider2D[] hits = Physics2D.OverlapPointAll(new Vector2(mouseWorld.x, mouseWorld.y));

        TreeResource clickedTree = null;
        GoldMineResource clickedMine = null;
        Health clickedEnemy = null;

        foreach (Collider2D hit in hits)
        {
            if (hit.isTrigger && hit.GetComponent<DefenseTower>() != null) continue;
            if (clickedTree == null) clickedTree = hit.GetComponent<TreeResource>();
            if (clickedMine == null) clickedMine = hit.GetComponent<GoldMineResource>();

            if (clickedEnemy == null)
            {
                Health h = hit.GetComponentInParent<Health>();
                if (h != null && !h.IsDead && h.team == Health.Team.Enemy) clickedEnemy = h;
            }
        }

        if (clickedEnemy != null)
        {
            foreach (UnitSelection unit in selectedUnits)
            {
                if (unit == null) continue;
                UnitCombat combat = unit.GetComponent<UnitCombat>();
                if (combat != null) combat.CommandAttackTarget(clickedEnemy);
                else unit.MoveTo(clickedEnemy.transform.position);
            }
            return;
        }

        if (clickedTree != null && !clickedTree.IsDepleted)
        {
            foreach (UnitSelection unit in selectedUnits)
            {
                if (unit == null) continue;
                unit.GetComponent<UnitCombat>()?.ClearCombatTarget();
                if (unit.unitRole == UnitSelection.UnitRole.Pawn) unit.CommandChopTree(clickedTree);
                else unit.MoveTo(clickedTree.transform.position);
            }
            return;
        }

        if (clickedMine != null && clickedMine.IsFull)
        {
            foreach (UnitSelection unit in selectedUnits)
            {
                if (unit == null) continue;
                unit.GetComponent<UnitCombat>()?.ClearCombatTarget();
                if (unit.unitRole == UnitSelection.UnitRole.Pawn) unit.CommandCollectGold(clickedMine);
                else unit.MoveTo(clickedMine.transform.position);
            }
            return;
        }

        for (int i = 0; i < selectedUnits.Count; i++)
        {
            UnitSelection unit = selectedUnits[i];
            if (unit == null) continue;
            unit.GetComponent<UnitCombat>()?.ClearCombatTarget();

            float offsetX = (i - (selectedUnits.Count - 1) / 2f) * unitSpacing;
            unit.MoveTo(new Vector3(mouseWorld.x + offsetX, mouseWorld.y, unit.transform.position.z));
        }
    }

    void AddUnit(UnitSelection unit)
    {
        if (unit == null || selectedUnits.Contains(unit)) return;
        selectedUnits.Add(unit);
        unit.SetSelected(true);
    }

    void ClearSelection()
    {
        foreach (UnitSelection unit in selectedUnits)
            if (unit != null) unit.SetSelected(false);
        selectedUnits.Clear();
    }

    Rect GetScreenRect(Vector3 start, Vector3 end)
    {
        return Rect.MinMaxRect(
            Mathf.Min(start.x, end.x), Mathf.Min(start.y, end.y),
            Mathf.Max(start.x, end.x), Mathf.Max(start.y, end.y)
        );
    }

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