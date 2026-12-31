
using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

[ExecuteAlways]
[RequireComponent(typeof(EdgeCollider2D))]
public class PathArrow : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LineRenderer lineRenderer;
    [SerializeField] private Transform arrowHead;

    [Header("Feedback Colours")]
    [SerializeField] private Color clearedColor = new Color32(0, 68, 97, 255);
    [SerializeField] private Color collidedColor = new Color32(136, 0, 21, 255);

    [Header("Path Points (Local Coordinates)")]
    [SerializeField] private Vector2[] pathPoints =
    {
        new Vector2(0, 0),
        new Vector2(0, 2),
        new Vector2(2, 2),
        new Vector2(2, 0)
    };

    [Header("Collider Settings")]
    [SerializeField] private float colliderRadius = 0.03f;

    [Header("Movement Settings")]
    [SerializeField] private float movementSpeed = 8f;
    [SerializeField] private float extraExitDistance = 10f;

    private EdgeCollider2D pathCollider;
    private float[] cumulativeDistances;
    private float totalPathLength;
    private bool isMoving;

    public bool IsMoving => isMoving;
    public float ColliderRadius => colliderRadius;
    public float TotalMovementDistance => totalPathLength + extraExitDistance;

    public Vector2 DirectionVector
    {
        get
        {
            if (pathPoints == null || pathPoints.Length < 2)
                return Vector2.right;

            return (pathPoints[pathPoints.Length - 1] -
                    pathPoints[pathPoints.Length - 2]).normalized;
        }
    }

    private void OnEnable()
    {
        UpdateVisual();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
            UpdateVisual();
    }

    // Receives a path calculated from the LevelData grid coordinates.
    public void SetPathFromWorldPoints(Vector3[] worldPoints)
    {
        if (worldPoints == null || worldPoints.Length < 2)
        {
            Debug.LogError("PathArrow received an invalid path.", this);
            return;
        }

        transform.position = worldPoints[0];

        pathPoints = new Vector2[worldPoints.Length];

        for (int i = 0; i < worldPoints.Length; i++)
        {
            Vector3 localPoint = transform.InverseTransformPoint(worldPoints[i]);

            pathPoints[i] = new Vector2(localPoint.x, localPoint.y);
        }

        cumulativeDistances = null;

        UpdateVisual();

        if (pathCollider != null)
            pathCollider.enabled = true;

        if (lineRenderer != null)
            lineRenderer.enabled = true;

        if (arrowHead != null)
            arrowHead.gameObject.SetActive(true);

        SetArrowColor(Color.white);
    }

    public void UpdateVisual()
    {
        if (pathPoints == null || pathPoints.Length < 2)
            return;

        if (pathCollider == null)
            pathCollider = GetComponent<EdgeCollider2D>();

        if (lineRenderer == null || arrowHead == null ||
            pathCollider == null)
            return;

        lineRenderer.useWorldSpace = false;
        lineRenderer.positionCount = pathPoints.Length;

        for (int i = 0; i < pathPoints.Length; i++)
        {
            lineRenderer.SetPosition(
                i,
                new Vector3(pathPoints[i].x, pathPoints[i].y, 0)
            );
        }

        pathCollider.points = pathPoints;
        pathCollider.edgeRadius = colliderRadius;

        Vector2 lastPoint = pathPoints[pathPoints.Length - 1];

        arrowHead.localPosition = lastPoint;

        float angle = Mathf.Atan2(
            DirectionVector.y,
            DirectionVector.x
        ) * Mathf.Rad2Deg;

        arrowHead.localRotation = Quaternion.Euler(0, 0, angle);

        CalculatePathLength();
    }

    private void CalculatePathLength()
    {
        if (pathPoints == null || pathPoints.Length < 2)
            return;

        cumulativeDistances = new float[pathPoints.Length];
        cumulativeDistances[0] = 0f;
        totalPathLength = 0f;

        for (int i = 1; i < pathPoints.Length; i++)
        {
            totalPathLength += Vector2.Distance(
                pathPoints[i - 1],
                pathPoints[i]
            );

            cumulativeDistances[i] = totalPathLength;
        }
    }

    public Vector2[] GetShapeAtProgress(float progress)
    {
        if (cumulativeDistances == null ||
            cumulativeDistances.Length != pathPoints.Length)
        {
            CalculatePathLength();
        }

        float windowEnd = progress + totalPathLength;

        List<Vector2> points = new List<Vector2>();

        points.Add(GetPointAtDistance(progress));

        for (int i = 1; i < pathPoints.Length; i++)
        {
            float distance = cumulativeDistances[i];

            if (distance > progress && distance < windowEnd)
                points.Add(pathPoints[i]);
        }

        points.Add(GetPointAtDistance(windowEnd));

        return points.ToArray();
    }

    public Vector2[] GetCurrentWorldPathPoints()
    {
        if (pathCollider == null)
            pathCollider = GetComponent<EdgeCollider2D>();

        if (pathCollider == null || !pathCollider.enabled)
            return Array.Empty<Vector2>();

        Vector2[] localPoints = pathCollider.points;
        Vector2[] worldPoints = new Vector2[localPoints.Length];

        for (int i = 0; i < localPoints.Length; i++)
        {
            worldPoints[i] =
                transform.TransformPoint(localPoints[i]);
        }

        return worldPoints;
    }

    public void StartExitAnimation(Action onComplete)
    {
        if (isMoving || !Application.isPlaying)
            return;

        SetArrowColor(clearedColor);

        StartCoroutine(ExitAnimation(onComplete));
    }

    public void PlayBlockedAnimation(float collisionProgress)
    {
        if (isMoving || !Application.isPlaying)
            return;

        SetArrowColor(collidedColor);

        StartCoroutine(BlockedAnimation(collisionProgress));
    }

    private void SetArrowColor(Color color)
    {
        if (lineRenderer != null)
        {
            lineRenderer.startColor = color;
            lineRenderer.endColor = color;
        }

        if (arrowHead != null)
        {
            SpriteRenderer headRenderer =
                arrowHead.GetComponent<SpriteRenderer>();

            if (headRenderer != null)
                headRenderer.color = color;
        }
    }

    private IEnumerator BlockedAnimation(float collisionProgress)
    {
        isMoving = true;

        collisionProgress = Mathf.Max(0f, collisionProgress);

        float progress = 0f;

        while (progress < collisionProgress)
        {
            progress = Mathf.MoveTowards(
                progress,
                collisionProgress,
                movementSpeed * Time.deltaTime
            );

            UpdateMovingShape(progress);
            yield return null;
        }

        while (progress > 0f)
        {
            progress = Mathf.MoveTowards(
                progress,
                0f,
                movementSpeed * Time.deltaTime
            );

            UpdateMovingShape(progress);
            yield return null;
        }

        UpdateMovingShape(0f);
        isMoving = false;
    }

    private IEnumerator ExitAnimation(Action onComplete)
    {
        isMoving = true;

        if (cumulativeDistances == null ||
            cumulativeDistances.Length != pathPoints.Length)
        {
            CalculatePathLength();
        }

        float progress = 0f;
        float finalProgress = TotalMovementDistance;

        while (progress < finalProgress)
        {
            progress = Mathf.MoveTowards(
                progress,
                finalProgress,
                movementSpeed * Time.deltaTime
            );

            UpdateMovingShape(progress);
            yield return null;
        }

        lineRenderer.enabled = false;
        arrowHead.gameObject.SetActive(false);
        pathCollider.enabled = false;

        onComplete?.Invoke();

        Destroy(gameObject);
    }

    private void UpdateMovingShape(float progress)
    {
        Vector2[] points = GetShapeAtProgress(progress);

        lineRenderer.positionCount = points.Length;

        for (int i = 0; i < points.Length; i++)
        {
            lineRenderer.SetPosition(
                i,
                new Vector3(points[i].x, points[i].y, 0)
            );
        }

        pathCollider.points = points;

        Vector2 headPosition = points[points.Length - 1];
        Vector2 previousPosition = points[points.Length - 2];

        arrowHead.localPosition = headPosition;

        Vector2 direction =
            (headPosition - previousPosition).normalized;

        float angle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg;

        arrowHead.localRotation = Quaternion.Euler(0, 0, angle);
    }

    private Vector2 GetPointAtDistance(float distance)
    {
        if (distance >= totalPathLength)
        {
            Vector2 finalPoint = pathPoints[pathPoints.Length - 1];

            return finalPoint +
                   DirectionVector * (distance - totalPathLength);
        }

        for (int i = 1; i < pathPoints.Length; i++)
        {
            if (distance <= cumulativeDistances[i])
            {
                float segmentLength =
                    cumulativeDistances[i] - cumulativeDistances[i - 1];

                if (segmentLength <= 0f)
                    return pathPoints[i];

                float t =
                    (distance - cumulativeDistances[i - 1]) /
                    segmentLength;

                return Vector2.Lerp(
                    pathPoints[i - 1],
                    pathPoints[i],
                    t
                );
            }
        }

        return pathPoints[pathPoints.Length - 1];
    }
}
