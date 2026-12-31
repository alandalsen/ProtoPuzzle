
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewLevel",
    menuName = "ProtoPuzzle/Level Data"
)]
public class LevelData : ScriptableObject
{
    [Header("Level Settings")]
    [Min(1)]
    public int boardWidth = 12;

    [Min(1)]
    public int boardHeight = 12;

    [Header("Arrow Paths")]
    public List<ArrowPathData> arrows = new List<ArrowPathData>();
}

[Serializable]
public class ArrowPathData
{
    public string arrowName = "Arrow";

    [Tooltip("Path points expressed as integer grid coordinates.")]
    public List<Vector2Int> pathPoints = new List<Vector2Int>();
}
