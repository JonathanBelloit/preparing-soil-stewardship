namespace Stewardship;

public enum Status { Pending, Approved, Declined }

public enum ApprovalResult { Approved, Declined, InsufficientFunds }

public record Expense(int Id, string Purpose, decimal Amount, Status Status);
public record BudgetView(decimal Limit, decimal Reserved, decimal Available, Expense[] Requests);

// One VBS budget for the lifetime of this demo. No real payments are made.
public class Budget(decimal limit)
{
    // The ID identifies the request even when the UI sorts or filters the rows.
    private readonly Dictionary<int, Expense> requests = [];
    private int nextId = 1;
    private readonly object gate = new();

    // Calculate the total from the records instead of keeping a second balance in sync.
    private decimal Reserved => requests.Values
        .Where(request => request.Status == Status.Approved)
        .Sum(request => request.Amount);

    public BudgetView View()
    {
        lock (gate)
        {
            decimal reserved = Reserved;
            return new BudgetView(limit, reserved, limit - reserved,
                requests.Values.OrderBy(request => request.Id).ToArray());
        }
    }

    public Expense Submit(string? purpose, decimal amount)
    {
        var name = ValidateSubmission(purpose, amount, limit);
        lock (gate)
        {
            var request = new Expense(nextId++, name, amount, Status.Pending);
            requests.Add(request.Id, request);
            return request;
        }
    }

    public static string ValidateSubmission(string? purpose, decimal amount, decimal limit)
    {
        if (string.IsNullOrWhiteSpace(purpose) || purpose.Trim().Length > 80)
            throw new ArgumentException("Enter a purpose between 1 and 80 characters.");
        if (amount <= 0 || decimal.Round(amount, 2) != amount)
            throw new ArgumentException("Use a positive amount in dollars and cents.");
        if (amount > limit)
            throw new ArgumentException("The request exceeds the entire VBS budget.");
        return purpose.Trim();
    }

    public static ApprovalResult EvaluateDecision(Expense expense, decimal availableFunds, bool approve)
    {
        var decision = approve ? Status.Approved : Status.Declined;
        var result = approve ? ApprovalResult.Approved : ApprovalResult.Declined;

        // A retry still succeeds when the original approval used the last cent.
        if (expense.Status != Status.Pending)
        {
            if (expense.Status == decision) return result;
            throw new InvalidOperationException("This request already has a final decision.");
        }

        if (approve && expense.Amount > availableFunds)
            return ApprovalResult.InsufficientFunds;

        return result;
    }

    public ApprovalResult Decide(int id, bool approve)
    {
        // Two clicks can arrive together. Check the balance and change the
        // request inside the same lock so both cannot spend the same dollars.
        lock (gate)
        {
            if (!requests.TryGetValue(id, out var request))
                throw new KeyNotFoundException("Request not found.");

            var result = EvaluateDecision(request, limit - Reserved, approve);
            if (request.Status == Status.Pending && result != ApprovalResult.InsufficientFunds)
            {
                requests[id] = request with { Status = approve ? Status.Approved : Status.Declined };
            }
            return result;
        }
    }
}
