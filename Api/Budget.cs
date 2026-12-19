namespace Stewardship;

public enum Status { Pending, Approved, Declined }

public record Expense(int Id, string Purpose, decimal Amount, Status Status);
public record BudgetView(decimal Limit, decimal Reserved, decimal Available, Expense[] Requests);

// One VBS budget for the lifetime of this demo. No real payments are made.
public class Budget(decimal limit)
{
    private readonly List<Expense> requests = [];
    private readonly object gate = new();

    // Calculate the total from the records instead of keeping a second balance in sync.
    private decimal Reserved => requests
        .Where(request => request.Status == Status.Approved)
        .Sum(request => request.Amount);

    public BudgetView View()
    {
        lock (gate)
        {
            decimal reserved = Reserved;
            return new BudgetView(limit, reserved, limit - reserved, requests.ToArray());
        }
    }

    public Expense Submit(string? purpose, decimal amount)
    {
        if (string.IsNullOrWhiteSpace(purpose) || purpose.Trim().Length > 80)
            throw new ArgumentException("Enter a purpose between 1 and 80 characters.");
        if (amount <= 0 || decimal.Round(amount, 2) != amount)
            throw new ArgumentException("Use a positive amount in dollars and cents.");
        // Volunteers can submit competing proposals. Only approval checks the remaining funds.
        if (amount > limit)
            throw new ArgumentException("The request exceeds the entire VBS budget.");

        lock (gate)
        {
            var request = new Expense(requests.Count + 1, purpose.Trim(), amount, Status.Pending);
            requests.Add(request);
            return request;
        }
    }

    public Expense Decide(int id, bool approve)
    {
        // Two clicks can arrive together. Check the balance and change the
        // request inside the same lock so both cannot spend the same dollars.
        lock (gate)
        {
            if (id < 1 || id > requests.Count)
                throw new KeyNotFoundException("Request not found.");

            var request = requests[id - 1];
            var decision = approve ? Status.Approved : Status.Declined;
            // A lost response can lead to a retry. Only the same decision on the same ID is safe.
            if (request.Status == decision) return request;
            if (request.Status != Status.Pending)
                throw new InvalidOperationException("This request already has a final decision.");
            if (approve && request.Amount > limit - Reserved)
                throw new InvalidOperationException("This request exceeds the remaining budget.");

            var reviewed = request with { Status = decision };
            requests[id - 1] = reviewed;
            return reviewed;
        }
    }
}
