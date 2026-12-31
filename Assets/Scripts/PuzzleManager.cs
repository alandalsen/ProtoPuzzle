using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

public class PuzzleManager : MonoBehaviour
{
    public static PuzzleManager Instance { get; private set; }

    [Header("Level Data")]
    [SerializeField] private LevelData[] levels;
    [SerializeField] private BoardGrid boardGrid;
    [SerializeField] private PathArrow pathArrowPrefab;

    [Header("Spawn Settings")]
    [SerializeField] private Transform spawnedArrowsRoot;

    [Header("References")]
    [SerializeField] private LivesManager livesManager;
    [SerializeField] private PuzzleViewportController viewportController;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject levelCompletePanel;
    [SerializeField] private TMP_Text levelText;

    [Header("Level Complete UI")]
    [SerializeField] private TMP_Text lastLevelMessageText;
    [SerializeField] private TMP_Text nextLevelButtonText;
    [SerializeField] private GameObject nextLevelButton;
    [SerializeField] private GameObject homeButton;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip arrowClickSound;
    [SerializeField] private AudioClip arrowCollisionSound;

    [Header("Detection")]
    [SerializeField] private float raycastDistance = 100f;
    [SerializeField] private float collisionCheckSpacing = 0.05f;
    [SerializeField] private float collisionPadding = 0.02f;
    [SerializeField] private float arrowTapRadius = 0.25f;

    private int currentLevel = 1;
    private int remainingArrows;
    private bool levelCompleted;
    private bool gameOver;

    private Transform ActiveLevelRoot => spawnedArrowsRoot;

    private bool IsLastLevel =>
        levels == null || currentLevel >= levels.Length;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Application.targetFrameRate = 60;

        currentLevel = PlayerPrefs.GetInt("CurrentLevel", 1);

        if (levels == null || levels.Length == 0)
        {
            Debug.LogError("No LevelData assets assigned to PuzzleManager.");
            return;
        }

        currentLevel = Mathf.Clamp(currentLevel, 1, levels.Length);
    }

    private void OnEnable()
    {
        if (livesManager != null)
            livesManager.OnGameOver += HandleGameOver;
    }

    private void OnDisable()
    {
        if (livesManager != null)
            livesManager.OnGameOver -= HandleGameOver;
    }

    private void Start()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (levelCompletePanel != null)
            levelCompletePanel.SetActive(false);

        if (boardGrid == null)
        {
            Debug.LogError("BoardGrid reference is missing!");
            return;
        }

        if (pathArrowPrefab == null)
        {
            Debug.LogError("PathArrow prefab reference is missing!");
            return;
        }

        CreateSpawnRoot();
        LoadCurrentLevel();

        if (livesManager == null)
            Debug.LogWarning("LivesManager reference is missing!");

        if (viewportController == null)
            Debug.LogWarning("PuzzleViewportController reference is missing!");
    }

    private void CreateSpawnRoot()
    {
        if (spawnedArrowsRoot != null)
            return;

        GameObject root = new GameObject("RuntimeArrows");
        root.transform.SetParent(boardGrid.transform, false);
        spawnedArrowsRoot = root.transform;
    }

    private void LoadCurrentLevel()
    {
        if (levels == null ||
            currentLevel < 1 ||
            currentLevel > levels.Length)
        {
            Debug.LogError("Requested level does not exist.");
            return;
        }

        LevelData levelData = levels[currentLevel - 1];

        if (levelData == null)
        {
            Debug.LogError($"Level Data at index {currentLevel - 1} is missing.");
            return;
        }

        // Configure the board using this level's dimensions.
        boardGrid.ConfigureBoard(
            levelData.boardWidth,
            levelData.boardHeight
        );

        // Refresh the camera viewport and fit the board.
        if (viewportController != null)
            viewportController.RefreshBoardView();

        ClearSpawnedArrows();

        levelCompleted = false;
        gameOver = false;

        UpdateLevelText();

        if (levelData.arrows == null || levelData.arrows.Count == 0)
        {
            remainingArrows = 0;
            Debug.LogWarning($"Level {currentLevel} contains no arrows.");
            return;
        }

        foreach (ArrowPathData arrowData in levelData.arrows)
        {
            if (arrowData == null ||
                arrowData.pathPoints == null ||
                arrowData.pathPoints.Count < 2)
            {
                Debug.LogWarning("Skipped an arrow with an invalid path.");
                continue;
            }

            Vector3[] worldPoints =
                new Vector3[arrowData.pathPoints.Count];

            for (int i = 0; i < arrowData.pathPoints.Count; i++)
            {
                worldPoints[i] =
                    boardGrid.CellToWorld(arrowData.pathPoints[i]);
            }

            PathArrow newArrow =
                Instantiate(pathArrowPrefab, spawnedArrowsRoot);

            newArrow.name = string.IsNullOrWhiteSpace(arrowData.arrowName)
                ? "Arrow"
                : arrowData.arrowName;

            newArrow.SetPathFromWorldPoints(worldPoints);
        }

        CountArrows();

        Debug.Log(
            $"Loaded Level {currentLevel}: {remainingArrows} arrows spawned."
        );
    }

    private void ClearSpawnedArrows()
    {
        if (spawnedArrowsRoot == null)
            return;

        for (int i = spawnedArrowsRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(spawnedArrowsRoot.GetChild(i).gameObject);
        }
    }

    private void UpdateLevelText()
    {
        if (levelText != null)
            levelText.text = "LEVEL " + currentLevel;
    }

    private void CountArrows()
    {
        if (ActiveLevelRoot == null)
        {
            remainingArrows = 0;
            return;
        }

        remainingArrows =
            ActiveLevelRoot.GetComponentsInChildren<PathArrow>().Length;
    }

    private void Update()
    {
        if (levelCompleted || gameOver)
            return;

        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            Vector2 touchPosition =
                Touchscreen.current.primaryTouch.position.ReadValue();

            int touchId =
                Touchscreen.current.primaryTouch.touchId.ReadValue();

            if (EventSystem.current != null &&
                EventSystem.current.IsPointerOverGameObject(touchId))
                return;

            TrySelectArrow(touchPosition);
            return;
        }

        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 mousePosition =
                Mouse.current.position.ReadValue();

            if (EventSystem.current != null &&
                EventSystem.current.IsPointerOverGameObject())
                return;

            TrySelectArrow(mousePosition);
        }
    }

    private void TrySelectArrow(Vector2 screenPosition)
    {
        Camera mainCamera = Camera.main;

        if (mainCamera == null || ActiveLevelRoot == null)
            return;

        Vector3 worldPosition =
            mainCamera.ScreenToWorldPoint(screenPosition);

        Vector2 tapPosition =
            new Vector2(worldPosition.x, worldPosition.y);

        PathArrow[] arrows =
            ActiveLevelRoot.GetComponentsInChildren<PathArrow>();

        PathArrow closestArrow = null;
        float closestDistance = float.MaxValue;

        foreach (PathArrow arrow in arrows)
        {
            if (arrow == null || arrow.IsMoving)
                continue;

            Vector2[] points = arrow.GetCurrentWorldPathPoints();

            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 closestPoint = GetClosestPointOnSegment(
                    tapPosition,
                    points[i],
                    points[i + 1]
                );

                float distance =
                    Vector2.Distance(tapPosition, closestPoint);

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestArrow = arrow;
                }
            }
        }

        if (closestArrow != null &&
            closestDistance <= arrowTapRadius)
        {
            TryMoveArrow(closestArrow);
        }
    }

    private Vector2 GetClosestPointOnSegment(
        Vector2 point,
        Vector2 start,
        Vector2 end)
    {
        Vector2 segment = end - start;
        float lengthSquared = segment.sqrMagnitude;

        if (lengthSquared == 0f)
            return start;

        float t = Mathf.Clamp01(
            Vector2.Dot(point - start, segment) / lengthSquared
        );

        return start + t * segment;
    }

    public void TryMoveArrow(PathArrow arrow)
    {
        if (arrow == null || arrow.IsMoving ||
            levelCompleted || gameOver)
            return;

        if (audioSource != null && arrowClickSound != null)
            audioSource.PlayOneShot(arrowClickSound);

        if (TryGetCollisionProgress(arrow, out float collisionProgress))
        {
            Debug.Log("Path blocked at progress: " + collisionProgress);

            if (audioSource != null && arrowCollisionSound != null)
                audioSource.PlayOneShot(arrowCollisionSound);

            arrow.PlayBlockedAnimation(collisionProgress);

            if (livesManager != null)
                livesManager.LoseLife();

            return;
        }

        Debug.Log("Path clear! Arrow exiting.");

        arrow.StartExitAnimation(ArrowCleared);
    }

    private bool TryGetCollisionProgress(
        PathArrow movingArrow,
        out float collisionProgress)
    {
        collisionProgress = 0f;

        if (ActiveLevelRoot == null)
            return false;

        PathArrow[] allArrows =
            ActiveLevelRoot.GetComponentsInChildren<PathArrow>();

        float progress = 0f;
        float maxProgress = movingArrow.TotalMovementDistance;

        while (progress <= maxProgress)
        {
            Vector2[] movingShape =
                movingArrow.GetShapeAtProgress(progress);

            for (int a = 0; a < allArrows.Length; a++)
            {
                PathArrow otherArrow = allArrows[a];

                if (otherArrow == null || otherArrow == movingArrow)
                    continue;

                Vector2[] otherShape =
                    otherArrow.GetCurrentWorldPathPoints();

                if (otherShape.Length < 2)
                    continue;

                float minimumDistance =
                    movingArrow.ColliderRadius +
                    otherArrow.ColliderRadius +
                    collisionPadding;

                if (ShapesOverlap(
                    movingArrow,
                    movingShape,
                    otherArrow,
                    otherShape,
                    minimumDistance))
                {
                    collisionProgress = progress;
                    return true;
                }
            }

            progress += collisionCheckSpacing;
        }

        return false;
    }

    private bool ShapesOverlap(
        PathArrow firstArrow,
        Vector2[] firstShape,
        PathArrow secondArrow,
        Vector2[] secondShape,
        float minimumDistance)
    {
        for (int i = 0; i < firstShape.Length - 1; i++)
        {
            Vector2 firstStart =
                firstArrow.transform.TransformPoint(firstShape[i]);

            Vector2 firstEnd =
                firstArrow.transform.TransformPoint(firstShape[i + 1]);

            for (int j = 0; j < secondShape.Length - 1; j++)
            {
                Vector2 secondStart = secondShape[j];
                Vector2 secondEnd = secondShape[j + 1];

                float distance = DistanceBetweenSegments(
                    firstStart,
                    firstEnd,
                    secondStart,
                    secondEnd
                );

                if (distance <= minimumDistance)
                    return true;
            }
        }

        return false;
    }

    private float DistanceBetweenSegments(
        Vector2 a,
        Vector2 b,
        Vector2 c,
        Vector2 d)
    {
        if (SegmentsIntersect(a, b, c, d))
            return 0f;

        float distance1 = DistancePointToSegment(a, c, d);
        float distance2 = DistancePointToSegment(b, c, d);
        float distance3 = DistancePointToSegment(c, a, b);
        float distance4 = DistancePointToSegment(d, a, b);

        return Mathf.Min(
            distance1,
            distance2,
            distance3,
            distance4
        );
    }

    private float DistancePointToSegment(
        Vector2 point,
        Vector2 start,
        Vector2 end)
    {
        Vector2 segment = end - start;
        float lengthSquared = segment.sqrMagnitude;

        if (lengthSquared == 0f)
            return Vector2.Distance(point, start);

        float t = Mathf.Clamp01(
            Vector2.Dot(point - start, segment) / lengthSquared
        );

        Vector2 closest = start + t * segment;

        return Vector2.Distance(point, closest);
    }

    private bool SegmentsIntersect(
        Vector2 a,
        Vector2 b,
        Vector2 c,
        Vector2 d)
    {
        float denominator =
            (b.x - a.x) * (d.y - c.y) -
            (b.y - a.y) * (d.x - c.x);

        if (Mathf.Abs(denominator) < 0.00001f)
            return false;

        float t =
            ((c.x - a.x) * (d.y - c.y) -
             (c.y - a.y) * (d.x - c.x)) / denominator;

        float u =
            ((c.x - a.x) * (b.y - a.y) -
             (c.y - a.y) * (b.x - a.x)) / denominator;

        return t >= 0f && t <= 1f &&
               u >= 0f && u <= 1f;
    }

    public void ArrowCleared()
    {
        if (levelCompleted || gameOver)
            return;

        remainingArrows = Mathf.Max(remainingArrows - 1, 0);

        Debug.Log("Remaining arrows: " + remainingArrows);

        if (remainingArrows == 0)
        {
            levelCompleted = true;

            Debug.Log("LEVEL " + currentLevel + " COMPLETED!");

            UpdateLevelCompleteUI();

            if (levelCompletePanel != null)
                levelCompletePanel.SetActive(true);
        }
    }

    private void UpdateLevelCompleteUI()
    {
        bool isLast = IsLastLevel;

        if (lastLevelMessageText != null)
        {
            lastLevelMessageText.gameObject.SetActive(isLast);

            if (isLast)
                lastLevelMessageText.text =
                    "Congrats! You've completed all levels.";
        }

        if (nextLevelButton != null)
            nextLevelButton.SetActive(!isLast);

        if (homeButton != null)
            homeButton.SetActive(true);

        if (nextLevelButtonText != null)
            nextLevelButtonText.text = "NEXT LEVEL";
    }

    private void HandleGameOver()
    {
        if (gameOver || levelCompleted)
            return;

        gameOver = true;

        Debug.Log("Displaying Game Over Panel.");

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }

    public void NextLevel()
    {
        if (!levelCompleted)
            return;

        if (currentLevel < levels.Length)
        {
            currentLevel++;

            PlayerPrefs.SetInt("CurrentLevel", currentLevel);
            PlayerPrefs.Save();

            if (levelCompletePanel != null)
                levelCompletePanel.SetActive(false);

            if (gameOverPanel != null)
                gameOverPanel.SetActive(false);

            if (livesManager != null)
                livesManager.ResetLives();

            LoadCurrentLevel();

            Debug.Log($"Starting Level {currentLevel}.");
        }
        else
        {
            GoToHome();
        }
    }

    public void RetryLevel()
    {
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    public void GoToHome()
    {
        PlayerPrefs.SetInt("CurrentLevel", 1);
        PlayerPrefs.Save();

        SceneManager.LoadScene("Home");
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}