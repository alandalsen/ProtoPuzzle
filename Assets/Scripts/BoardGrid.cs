
using UnityEngine;

[RequireComponent(typeof(Grid))]
public class BoardGrid : MonoBehaviour
{
    private Grid grid;

    [Header("Board Dimensions")]
    [Min(1)] [SerializeField] private int boardWidth = 12;
    [Min(1)] [SerializeField] private int boardHeight = 12;

    public int BoardWidth => boardWidth;
    public int BoardHeight => boardHeight;

    public float CellSizeX => grid.cellSize.x;
    public float CellSizeY => grid.cellSize.y;

    public Vector2 BoardSize
    {
        get
        {
            GetGrid();

            return new Vector2(
                boardWidth * CellSizeX * Mathf.Abs(transform.lossyScale.x),
                boardHeight * CellSizeY * Mathf.Abs(transform.lossyScale.y)
            );
        }
    }

    public Vector2 BoardCenter
    {
        get
        {
            return transform.position;
        }
    }

    private void Awake()
    {
        GetGrid();
    }

    private void OnValidate()
    {
        boardWidth = Mathf.Max(1, boardWidth);
        boardHeight = Mathf.Max(1, boardHeight);
        GetGrid();
    }

    private void GetGrid()
    {
        if (grid == null)
            grid = GetComponent<Grid>();
    }

    public void ConfigureBoard(int width, int height)
    {
        boardWidth = Mathf.Max(1, width);
        boardHeight = Mathf.Max(1, height);
    }

    public Vector3 CellToWorld(Vector2Int cell)
    {
        GetGrid();

        Vector3 localPosition = grid.GetCellCenterLocal(
            new Vector3Int(cell.x, cell.y, 0)
        );

        localPosition.x -= boardWidth * CellSizeX * 0.5f;
        localPosition.y -= boardHeight * CellSizeY * 0.5f;

        return transform.TransformPoint(localPosition);
    }

    public Vector2Int WorldToCell(Vector3 worldPosition)
    {
        GetGrid();

        Vector3 localPosition = transform.InverseTransformPoint(worldPosition);

        localPosition.x += boardWidth * CellSizeX * 0.5f;
        localPosition.y += boardHeight * CellSizeY * 0.5f;

        Vector3Int cell = grid.WorldToCell(
            transform.TransformPoint(localPosition)
        );

        return new Vector2Int(cell.x, cell.y);
    }

    public Vector3 SnapToGrid(Vector3 worldPosition)
    {
        return CellToWorld(WorldToCell(worldPosition));
    }

    public Bounds GetBoardBounds()
    {
        Vector2 size = BoardSize;

        return new Bounds(
            BoardCenter,
            new Vector3(size.x, size.y, 0.1f)
        );
    }
}
