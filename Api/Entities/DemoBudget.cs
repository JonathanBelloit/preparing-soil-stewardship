using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Stewardship;

public sealed class DemoBudget
{
    public int Id { get; set; }
    public int ChurchId { get; set; }
    [Precision(18, 2)] public decimal Limit { get; set; }
    [ConcurrencyCheck] public long Version { get; set; }
    public List<DemoExpense> Requests { get; } = [];
}

public sealed class DemoExpense
{
    public int Id { get; set; }
    public int DemoBudgetId { get; set; }
    [MaxLength(80)] public required string Purpose { get; set; }
    [Precision(18, 2)] public decimal Amount { get; set; }
    [ConcurrencyCheck] public Status Status { get; set; }

    public Expense Snapshot() => new(Id, Purpose, Amount, Status);
}
