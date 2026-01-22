namespace DataAnonymizer.Domain.Models;

public sealed class DataRow
{
    public DataRow(IReadOnlyList<DataCell> cells)
    {
        Cells = cells ?? throw new ArgumentNullException(nameof(cells));
    }

    public IReadOnlyList<DataCell> Cells { get; }

    public DataCell this[int index] => Cells[index];
}
