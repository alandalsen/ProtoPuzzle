
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class ProtoPuzzleLevelEditor : EditorWindow
{
    private LevelData levelData;
    private string arrowName = "Arrow";
    private readonly List<Vector2Int> currentPath = new List<Vector2Int>();

    private Vector2 scrollPosition;
    private const float CellSize = 32f;

    private int selectedArrowIndex = -1;
    private int editingArrowIndex = -1;
    private bool isPainting;

    private readonly List<string> validationErrors = new List<string>();
    private bool hasValidated;

    private static readonly Color PathColor = new Color(0.3f, 0.75f, 1f);
    private static readonly Color SavedArrowColor = new Color(0.25f, 0.55f, 0.8f);

    [MenuItem("Window/ProtoPuzzle/Level Editor")]
    public static void OpenWindow()
    {
        ProtoPuzzleLevelEditor window =
            GetWindow<ProtoPuzzleLevelEditor>("ProtoPuzzle Editor");

        window.minSize = new Vector2(450, 500);
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("ProtoPuzzle Level Editor", EditorStyles.boldLabel);
        EditorGUILayout.Space(8);

        LevelData newLevelData = (LevelData)EditorGUILayout.ObjectField(
            "Level Data", levelData, typeof(LevelData), false);

        if (newLevelData != levelData)
        {
            StopPainting();
            levelData = newLevelData;
            currentPath.Clear();
            selectedArrowIndex = -1;
            editingArrowIndex = -1;
            arrowName = "Arrow";
            hasValidated = false;
        }

        if (levelData == null)
        {
            EditorGUILayout.HelpBox("Select a Level Data asset to begin.", MessageType.Info);
            return;
        }

        EditorGUILayout.Space(8);

        EditorGUI.BeginChangeCheck();

        int width = EditorGUILayout.IntField("Board Width", levelData.boardWidth);
        int height = EditorGUILayout.IntField("Board Height", levelData.boardHeight);

        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(levelData, "Change Board Size");
            levelData.boardWidth = Mathf.Max(1, width);
            levelData.boardHeight = Mathf.Max(1, height);
            EditorUtility.SetDirty(levelData);
            hasValidated = false;
        }

        EditorGUILayout.Space(10);
        DrawSavedArrowManagement();

        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            editingArrowIndex >= 0 ? "Edit Arrow Path" : "Draw New Arrow Path",
            EditorStyles.boldLabel);

        arrowName = EditorGUILayout.TextField("Arrow Name", arrowName);

        EditorGUILayout.HelpBox(
            "Click and drag across the grid to draw an arrow. " +
            "Start at the tail and finish at the arrowhead. " +
            "Change direction to create turns.",
            MessageType.Info);

        scrollPosition = EditorGUILayout.BeginScrollView(
            scrollPosition, GUILayout.ExpandHeight(true));

        DrawGrid();

        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField($"Current Path Points: {currentPath.Count}");

        EditorGUILayout.BeginHorizontal();

        GUI.enabled = currentPath.Count > 0 && !isPainting;

        if (GUILayout.Button("Undo Last Point"))
        {
            currentPath.RemoveAt(currentPath.Count - 1);
            hasValidated = false;
            Repaint();
        }

        if (GUILayout.Button("Clear Path"))
        {
            currentPath.Clear();
            hasValidated = false;
            Repaint();
        }

        EditorGUILayout.EndHorizontal();
        GUI.enabled = true;

        if (editingArrowIndex >= 0)
        {
            GUI.enabled = currentPath.Count >= 2 && !isPainting;

            if (GUILayout.Button("Save Changes", GUILayout.Height(32)))
                SaveArrow();

            GUI.enabled = true;

            if (GUILayout.Button("Cancel Editing"))
                CancelEditing();
        }
        else
        {
            GUI.enabled = currentPath.Count >= 2 && !isPainting;

            if (GUILayout.Button("Finish Arrow", GUILayout.Height(32)))
                SaveArrow();

            GUI.enabled = true;
        }

        EditorGUILayout.Space(10);

        if (GUILayout.Button("Validate Level", GUILayout.Height(32)))
        {
            ValidateCompleteLevel();
        }

        if (hasValidated)
            DrawValidationResults();

        EditorGUILayout.Space(8);

        EditorGUILayout.LabelField(
            $"Saved Arrows: {levelData.arrows.Count}",
            EditorStyles.boldLabel);
    }

    private void DrawSavedArrowManagement()
    {
        EditorGUILayout.LabelField("Saved Arrow Management", EditorStyles.boldLabel);

        if (levelData.arrows.Count == 0)
        {
            EditorGUILayout.HelpBox("No arrows have been saved yet.", MessageType.Info);
            selectedArrowIndex = -1;
            return;
        }

        selectedArrowIndex = Mathf.Clamp(
            selectedArrowIndex, 0, levelData.arrows.Count - 1);

        string[] arrowNames = new string[levelData.arrows.Count];

        for (int i = 0; i < levelData.arrows.Count; i++)
            arrowNames[i] = $"{i + 1}. {levelData.arrows[i].arrowName}";

        selectedArrowIndex = EditorGUILayout.Popup(
            "Select Arrow", selectedArrowIndex, arrowNames);

        EditorGUILayout.BeginHorizontal();

        GUI.enabled = editingArrowIndex < 0 && !isPainting;

        if (GUILayout.Button("Edit Selected"))
            LoadArrowForEditing();

        if (GUILayout.Button("Delete Selected"))
            DeleteSelectedArrow();

        EditorGUILayout.EndHorizontal();
        GUI.enabled = true;

        if (editingArrowIndex >= 0)
        {
            EditorGUILayout.HelpBox(
                $"Currently editing: {arrowName}", MessageType.Warning);
        }
    }

    private void DrawGrid()
    {
        float gridWidth = levelData.boardWidth * CellSize;
        float gridHeight = levelData.boardHeight * CellSize;

        Rect gridRect = GUILayoutUtility.GetRect(gridWidth, gridHeight);

        EditorGUI.DrawRect(gridRect, new Color(0.18f, 0.18f, 0.18f));

        for (int y = 0; y < levelData.boardHeight; y++)
        {
            for (int x = 0; x < levelData.boardWidth; x++)
            {
                Rect cellRect = new Rect(
                    gridRect.x + x * CellSize,
                    gridRect.y + y * CellSize,
                    CellSize,
                    CellSize);

                EditorGUI.DrawRect(cellRect, new Color(0.28f, 0.28f, 0.28f));

                EditorGUI.DrawRect(
                    new Rect(cellRect.x + 1, cellRect.y + 1,
                        CellSize - 2, CellSize - 2),
                    new Color(0.2f, 0.2f, 0.2f));
            }
        }

        for (int i = 0; i < levelData.arrows.Count; i++)
        {
            if (i == editingArrowIndex)
                continue;

            DrawArrow(levelData.arrows[i].pathPoints, gridRect, SavedArrowColor);
        }

        DrawArrow(currentPath, gridRect, PathColor);
        HandleGridInput(gridRect);
    }

    private void DrawArrow(List<Vector2Int> path, Rect gridRect, Color color)
    {
        if (path == null || path.Count == 0)
            return;

        for (int i = 0; i < path.Count; i++)
        {
            Rect cellRect = GetCellRect(path[i], gridRect);

            EditorGUI.DrawRect(
                new Rect(cellRect.x + 5, cellRect.y + 5,
                    CellSize - 10, CellSize - 10),
                i == path.Count - 1 ? Color.white : color);
        }
    }

    private Rect GetCellRect(Vector2Int cell, Rect gridRect)
    {
        int guiY = levelData.boardHeight - 1 - cell.y;

        return new Rect(
            gridRect.x + cell.x * CellSize,
            gridRect.y + guiY * CellSize,
            CellSize,
            CellSize);
    }

    private void HandleGridInput(Rect gridRect)
    {
        Event e = Event.current;

        int controlId = GUIUtility.GetControlID(FocusType.Passive);

        if (e.type == EventType.MouseDown && gridRect.Contains(e.mousePosition))
        {
            Vector2Int cell = GetGridPosition(e.mousePosition, gridRect);

            if (e.button == 0)
            {
                if (IsCellOccupied(cell))
                {
                    e.Use();
                    return;
                }

                isPainting = true;
                currentPath.Clear();
                currentPath.Add(cell);

                GUIUtility.hotControl = controlId;
                hasValidated = false;

                Repaint();
                e.Use();
            }
            else if (e.button == 1)
            {
                RemoveArrowAt(cell);
                e.Use();
            }
        }
        else if (e.type == EventType.MouseDrag &&
                 isPainting &&
                 GUIUtility.hotControl == controlId)
        {
            if (gridRect.Contains(e.mousePosition))
            {
                Vector2Int cell = GetGridPosition(e.mousePosition, gridRect);
                AddDraggedCell(cell);
            }

            Repaint();
            e.Use();
        }
        else if (e.type == EventType.MouseUp &&
                 e.button == 0 &&
                 isPainting &&
                 GUIUtility.hotControl == controlId)
        {
            StopPainting();
            GUIUtility.hotControl = 0;

            if (currentPath.Count >= 2)
                SaveArrow();
            else
                currentPath.Clear();

            Repaint();
            e.Use();
        }
    }

    private Vector2Int GetGridPosition(Vector2 mousePosition, Rect gridRect)
    {
        int x = Mathf.FloorToInt((mousePosition.x - gridRect.x) / CellSize);
        int guiY = Mathf.FloorToInt((mousePosition.y - gridRect.y) / CellSize);
        int y = levelData.boardHeight - 1 - guiY;

        return new Vector2Int(x, y);
    }

    private void AddDraggedCell(Vector2Int target)
    {
        if (!IsInsideBoard(target) || currentPath.Count == 0)
            return;

        Vector2Int last = currentPath[currentPath.Count - 1];

        if (target == last)
            return;

        if (target.x != last.x && target.y != last.y)
        {
            Vector2 difference = (Vector2)(target - last);

            if (Mathf.Abs(difference.x) >= Mathf.Abs(difference.y))
                target.y = last.y;
            else
                target.x = last.x;
        }

        int distance = Mathf.Abs(target.x - last.x) +
                       Mathf.Abs(target.y - last.y);

        int stepX = target.x == last.x ? 0 : (target.x > last.x ? 1 : -1);
        int stepY = target.y == last.y ? 0 : (target.y > last.y ? 1 : -1);

        Vector2Int next = last;

        for (int i = 0; i < distance; i++)
        {
            next += new Vector2Int(stepX, stepY);

            if (!IsInsideBoard(next) ||
                currentPath.Contains(next) ||
                IsCellOccupied(next))
                break;

            currentPath.Add(next);
        }

        hasValidated = false;
    }

    private bool IsInsideBoard(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < levelData.boardWidth &&
               cell.y >= 0 && cell.y < levelData.boardHeight;
    }

    private bool IsCellOccupied(Vector2Int cell)
    {
        for (int i = 0; i < levelData.arrows.Count; i++)
        {
            if (i == editingArrowIndex)
                continue;

            ArrowPathData arrow = levelData.arrows[i];

            if (arrow.pathPoints != null && arrow.pathPoints.Contains(cell))
                return true;
        }

        return false;
    }

    private void StopPainting()
    {
        isPainting = false;
    }

    private void LoadArrowForEditing()
    {
        if (selectedArrowIndex < 0 ||
            selectedArrowIndex >= levelData.arrows.Count)
            return;

        ArrowPathData arrow = levelData.arrows[selectedArrowIndex];

        currentPath.Clear();
        currentPath.AddRange(arrow.pathPoints);

        arrowName = arrow.arrowName;
        editingArrowIndex = selectedArrowIndex;
        hasValidated = false;

        Repaint();
        Debug.Log($"Editing {arrowName}.");
    }

    private void SaveArrow()
    {
        if (currentPath.Count < 2)
            return;

        List<string> errors = ValidatePath(
            currentPath,
            arrowName,
            editingArrowIndex);

        if (errors.Count > 0)
        {
            validationErrors.Clear();
            validationErrors.AddRange(errors);
            hasValidated = true;

            Debug.LogWarning("Arrow was not saved because it failed validation.");
            Repaint();
            return;
        }

        Undo.RecordObject(levelData, "Save Arrow Path");

        ArrowPathData arrow = new ArrowPathData
        {
            arrowName = string.IsNullOrWhiteSpace(arrowName)
                ? "Arrow"
                : arrowName,
            pathPoints = new List<Vector2Int>(currentPath)
        };

        if (editingArrowIndex >= 0 &&
            editingArrowIndex < levelData.arrows.Count)
        {
            levelData.arrows[editingArrowIndex] = arrow;
            selectedArrowIndex = editingArrowIndex;
            Debug.Log($"Updated {arrow.arrowName}.");
        }
        else
        {
            levelData.arrows.Add(arrow);
            selectedArrowIndex = levelData.arrows.Count - 1;
            Debug.Log($"Saved {arrow.arrowName}.");
        }

        EditorUtility.SetDirty(levelData);
        AssetDatabase.SaveAssets();

        currentPath.Clear();
        editingArrowIndex = -1;
        arrowName = "Arrow";

        hasValidated = false;
        Repaint();
    }

    private List<string> ValidatePath(
        List<Vector2Int> path,
        string name,
        int ignoredArrowIndex)
    {
        List<string> errors = new List<string>();
        string displayName = string.IsNullOrWhiteSpace(name) ? "Arrow" : name;

        if (path == null || path.Count < 2)
        {
            errors.Add($"{displayName}: Path must contain at least two points.");
            return errors;
        }

        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

        for (int i = 0; i < path.Count; i++)
        {
            Vector2Int cell = path[i];

            if (!IsInsideBoard(cell))
            {
                errors.Add($"{displayName}: Cell {cell} is outside the board.");
                continue;
            }

            if (!visited.Add(cell))
                errors.Add($"{displayName}: Cell {cell} is used more than once.");

            if (i > 0)
            {
                Vector2Int previous = path[i - 1];
                int distance = Mathf.Abs(cell.x - previous.x) +
                               Mathf.Abs(cell.y - previous.y);

                if (distance != 1)
                {
                    errors.Add(
                        $"{displayName}: Path between {previous} and {cell} " +
                        "must use adjacent horizontal or vertical cells.");
                }
            }

            for (int j = 0; j < levelData.arrows.Count; j++)
            {
                if (j == ignoredArrowIndex)
                    continue;

                ArrowPathData other = levelData.arrows[j];

                if (other.pathPoints != null &&
                    other.pathPoints.Contains(cell))
                {
                    errors.Add(
                        $"{displayName}: Cell {cell} overlaps with " +
                        $"'{other.arrowName}'.");
                }
            }
        }

        return errors;
    }

    private void ValidateCompleteLevel()
    {
        validationErrors.Clear();

        if (levelData.boardWidth < 1 || levelData.boardHeight < 1)
            validationErrors.Add("Board dimensions must both be at least 1.");

        if (levelData.arrows.Count == 0)
            validationErrors.Add("The level does not contain any arrows.");

        for (int i = 0; i < levelData.arrows.Count; i++)
        {
            ArrowPathData arrow = levelData.arrows[i];

            validationErrors.AddRange(
                ValidatePath(
                    arrow.pathPoints,
                    arrow.arrowName,
                    i));
        }

        hasValidated = true;

        if (validationErrors.Count == 0)
            Debug.Log($"Level '{levelData.name}' passed validation.");
        else
            Debug.LogWarning(
                $"Level '{levelData.name}' has {validationErrors.Count} validation error(s).");

        Repaint();
    }

    private void DrawValidationResults()
    {
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Validation Results", EditorStyles.boldLabel);

        if (validationErrors.Count == 0)
        {
            EditorGUILayout.HelpBox(
                "All checks passed. No validation errors found.",
                MessageType.Info);
            return;
        }

        EditorGUILayout.HelpBox(
            $"{validationErrors.Count} validation error(s) found:",
            MessageType.Error);

        foreach (string error in validationErrors)
            EditorGUILayout.LabelField("• " + error, EditorStyles.wordWrappedLabel);
    }

    private void DeleteSelectedArrow()
    {
        if (selectedArrowIndex < 0 ||
            selectedArrowIndex >= levelData.arrows.Count)
            return;

        string name = levelData.arrows[selectedArrowIndex].arrowName;

        if (!EditorUtility.DisplayDialog(
            "Delete Arrow",
            $"Are you sure you want to delete {name}?",
            "Delete",
            "Cancel"))
            return;

        Undo.RecordObject(levelData, "Delete Arrow");

        if (editingArrowIndex == selectedArrowIndex)
            CancelEditing();
        else if (editingArrowIndex > selectedArrowIndex)
            editingArrowIndex--;

        levelData.arrows.RemoveAt(selectedArrowIndex);

        selectedArrowIndex = levelData.arrows.Count > 0
            ? Mathf.Clamp(selectedArrowIndex, 0, levelData.arrows.Count - 1)
            : -1;

        EditorUtility.SetDirty(levelData);
        AssetDatabase.SaveAssets();

        hasValidated = false;
        Debug.Log($"Deleted {name}.");
        Repaint();
    }

    private void RemoveArrowAt(Vector2Int position)
    {
        for (int i = levelData.arrows.Count - 1; i >= 0; i--)
        {
            if (i == editingArrowIndex)
                continue;

            ArrowPathData arrow = levelData.arrows[i];

            if (arrow.pathPoints != null &&
                arrow.pathPoints.Contains(position))
            {
                Undo.RecordObject(levelData, "Delete Arrow");

                levelData.arrows.RemoveAt(i);

                if (editingArrowIndex > i)
                    editingArrowIndex--;

                selectedArrowIndex = levelData.arrows.Count > 0
                    ? Mathf.Clamp(i, 0, levelData.arrows.Count - 1)
                    : -1;

                EditorUtility.SetDirty(levelData);
                AssetDatabase.SaveAssets();

                hasValidated = false;
                Debug.Log($"Deleted {arrow.arrowName}.");
                Repaint();
                return;
            }
        }
    }

    private void CancelEditing()
    {
        StopPainting();
        currentPath.Clear();
        editingArrowIndex = -1;
        arrowName = "Arrow";
        hasValidated = false;
        Repaint();
    }
}
