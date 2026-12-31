using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class PuzzleViewportController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform puzzleViewport;
    [SerializeField] private BoardGrid boardGrid;

    [Header("Zoom")]
    [SerializeField] private float zoomOutLimit = 1f;
    [SerializeField] private float zoomInLimit = 3f;
    [SerializeField] private float zoomSensitivity = 0.01f;

    [Header("Pan")]
    [SerializeField] private float panSensitivity = 1f;

    private Camera boardCamera;
    private float defaultOrthographicSize;
    private Vector3 defaultCameraPosition;
    private float previousPinchDistance;
    private Vector2 previousTwoFingerCenter;
    private bool isPinching;

    private void Awake()
    {
        boardCamera = GetComponent<Camera>();
    }

    private void Start()
    {
        if (puzzleViewport == null || boardGrid == null)
        {
            Debug.LogError(
                "PuzzleViewportController is missing its references.", this);
            enabled = false;
            return;
        }

        RefreshBoardView();
    }

    public void RefreshBoardView()
    {
        if (puzzleViewport == null || boardGrid == null ||
            boardCamera == null)
            return;

        ConfigureCameraViewport();
        FitBoard();
    }

    private void ConfigureCameraViewport()
    {
        Vector3[] corners = new Vector3[4];
        puzzleViewport.GetWorldCorners(corners);

        Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(
            null, corners[0]);

        Vector2 topRight = RectTransformUtility.WorldToScreenPoint(
            null, corners[2]);

        float x = bottomLeft.x / Screen.width;
        float y = bottomLeft.y / Screen.height;
        float width = (topRight.x - bottomLeft.x) / Screen.width;
        float height = (topRight.y - bottomLeft.y) / Screen.height;

        boardCamera.rect = new Rect(x, y, width, height);
    }

    public void FitBoard()
    {
        if (boardGrid == null || boardCamera == null)
            return;

        Vector2 boardSize = boardGrid.BoardSize;

        float halfHeight = boardSize.y * 0.5f;
        float halfWidth = boardSize.x * 0.5f;

        float viewportAspect = boardCamera.aspect;

        defaultOrthographicSize = Mathf.Max(
            halfHeight,
            halfWidth / viewportAspect
        ) * 1.12f;

        Vector2 center = boardGrid.BoardCenter;

        defaultCameraPosition = new Vector3(
            center.x,
            center.y,
            boardCamera.transform.position.z
        );

        boardCamera.orthographic = true;
        boardCamera.orthographicSize = defaultOrthographicSize;
        boardCamera.transform.position = defaultCameraPosition;
    }

    private void Update()
    {
        HandleTouchGestures();
    }

    private void HandleTouchGestures()
    {
        if (Touchscreen.current == null)
            return;

        var touches = Touchscreen.current.touches;

        if (touches.Count < 2 ||
            !touches[0].press.isPressed ||
            !touches[1].press.isPressed)
        {
            isPinching = false;
            return;
        }

        Vector2 first = touches[0].position.ReadValue();
        Vector2 second = touches[1].position.ReadValue();

        float currentDistance = Vector2.Distance(first, second);
        Vector2 currentCenter = (first + second) * 0.5f;

        if (!isPinching)
        {
            previousPinchDistance = currentDistance;
            previousTwoFingerCenter = currentCenter;
            isPinching = true;
            return;
        }

        float difference = currentDistance - previousPinchDistance;

        float zoomFactor = 1f - difference * zoomSensitivity;
        boardCamera.orthographicSize = Mathf.Clamp(
            boardCamera.orthographicSize * zoomFactor,
            defaultOrthographicSize / zoomInLimit,
            defaultOrthographicSize * zoomOutLimit
        );

        Vector2 centerMovement = currentCenter - previousTwoFingerCenter;

        Vector3 worldMovement = boardCamera.ScreenToWorldPoint(
            new Vector3(currentCenter.x, currentCenter.y, 0f)
        ) - boardCamera.ScreenToWorldPoint(
            new Vector3(
                currentCenter.x - centerMovement.x * panSensitivity,
                currentCenter.y - centerMovement.y * panSensitivity,
                0f
            )
        );

        boardCamera.transform.position += worldMovement;

        previousPinchDistance = currentDistance;
        previousTwoFingerCenter = currentCenter;
    }

    public void ResetView()
    {
        if (boardCamera == null)
            return;

        boardCamera.transform.position = defaultCameraPosition;
        boardCamera.orthographicSize = defaultOrthographicSize;
    }
}