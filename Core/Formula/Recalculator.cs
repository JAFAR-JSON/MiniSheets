using MiniSheets.Core.Model;
using MiniSheets.Shared;

namespace MiniSheets.Core.Formula;

/// <summary>
/// Owns the dependency graph.
/// Is the subscriber in the subscriber/publisher pattern.
/// Any time the Workbook stored in WorkbookController is changed,
/// the Recalculator is marked as dirty.
/// Then, when asked to CalculateCell, it Recalculates the sheet first.
/// </summary>
public class Recalculator : IWorkbookChangedSubscriber
{
    private readonly WorkbookController  _workbookController;

    private Workbook  _workbook => _workbookController.GetWorkbook();
    private DependencyGraph<CellKey> _dependencyGraph { get; set; } = new();
    private bool _isCalculated = false;

    public Recalculator(WorkbookController workbookController)
    {
        _workbookController  = workbookController;
    }

    public void Update()
    {
        _isCalculated = false;
    }

    /// <summary>
    /// Calculates the sheet, discards any existing state.
    /// </summary>
    public RecalculationInfo CalculateSheet()
    {
        _dependencyGraph = new();
        _isCalculated = true;

        Sheet sheet = _workbook.Sheet;

        foreach (var kvp in sheet.Cells)
        {
            CellKey cellKey = kvp.Key;
            Cell    cell    = kvp.Value;

            if (cell.Ast is null)
            {
                throw new ArgumentException("Cell's AST cannont be null.");
            }

            List<CellKey> dependencies = GetDependencies(cell.Ast);
            _dependencyGraph.Add(cellKey, dependencies);
        }

        var sortedGraph = _dependencyGraph.Sort();
        return new RecalculationInfo(sortedGraph.Item1, sortedGraph.Item2);
    }

    /// <summary>
    /// Calculates the cell identified by the given key, discards any existing state.
    /// If the sheet hasn't been calculated yet, then recalculates the sheet first.
    /// TODO: This is quite inefficient, fix later.
    /// </summary>
    public RecalculationInfo CalculateCell(CellKey cellKey)
    {
        RecalculationInfo existingInfo = new RecalculationInfo(new(), new());
        if (!_isCalculated)
        {
            existingInfo = CalculateSheet();
        }

        Cell cell = _workbook.Sheet.GetCell(cellKey);
        if (cell.Ast is null)
        {
            throw new ArgumentException("Cell's AST cannont be null.");
        }

        List<CellKey> dependencies = GetDependencies(cell.Ast);
        _dependencyGraph.RemoveAllDependencies(cellKey);
        _dependencyGraph.Add(cellKey, dependencies);

        return ResolveExistingAndNewInfo
            (existingInfo, ConvertSortToRecalculationInfo(_dependencyGraph.Sort()));
    }

    private RecalculationInfo ConvertSortToRecalculationInfo
        (Tuple<List<CellKey>, List<CellKey>> unconverted)
        => new RecalculationInfo(unconverted.Item1, unconverted.Item2);

    private RecalculationInfo ResolveExistingAndNewInfo
        (RecalculationInfo existingInfo, RecalculationInfo newInfo)
    {
        // Ehhh, good enough :)
        existingInfo.SortedEvaluationOrder.AddRange(newInfo.SortedEvaluationOrder);
        existingInfo.Circular.AddRange(newInfo.Circular);
        return existingInfo;
    }

    private List<CellKey> GetDependencies(AstNode ast)
    {
        // Console.WriteLine($"DEBUG: GetDependencies(ast: {ast})");
        // TODO: Maybe recursion isn't the best thing way to do things here (in terms of performance).
        switch (ast)
        {
            case AstNode.Unary   a:
                return GetDependencies(a.Body);

            case AstNode.Binary  a:
                return GetDependencies(a.Left).Concat(GetDependencies(a.Right)).ToList();

            case AstNode.Call    a:
            {
                List<CellKey> cellKeys = new();
                // Console.WriteLine($"DEBUG: GetDependencies(arguments: {a.Arguments.Length})");
                foreach (var argument in a.Arguments)
                {
                    cellKeys.AddRange(GetDependencies(argument));
                    // Console.WriteLine($"DEBUG: GetDependencies(current_cells: {cellKeys.Count})");
                }
                // Console.WriteLine($"DEBUG: GetDependencies(total_cells: {cellKeys.Count})");
                return cellKeys;
            }

            case AstNode.Primary.Cell a:
                return new List<CellKey>
                    (new[] { new CellKey(a.Column, a.Row) });

            case AstNode.Primary.Range a:
                return GetRangeDependencies(a);

            default: return new List<CellKey>();
        }
    }

    /// <summary>
    /// TODO: I think it might be a good idea to refactor this in the future,
    /// since this is not very performant, though I feel like that would require
    /// modifying DependencyGraph, which might take a while.
    /// </summary>
    private List<CellKey> GetRangeDependencies(AstNode.Primary.Range range)
    {
        CanonRange canonRange = RangeCanonizer.GetCanonRange(range);
        List<CellKey> cellKeys = new();

        // Console.WriteLine($"DEBUG: GetRangeDependencies(canonRange: {canonRange})");
        for (int i = canonRange.ColumnStart; i < canonRange.ColumnStart + canonRange.ColumnLength; ++i)
        {
            // Console.WriteLine($"DEBUG: GetRangeDependencies({i})");
            for (int j = canonRange.RowStart; j < canonRange.RowStart + canonRange.RowLength; ++j)
            {
                // Console.WriteLine($"DEBUG: GetRangeDependencies({i}, {j})");
                cellKeys.Add(new CellKey(i, j));
            }
        }

        return cellKeys;
    }
}
