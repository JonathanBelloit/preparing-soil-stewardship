# Preparing Soil Stewardship

## Lesson 1 — When should the budget change?

Imagine you are the treasurer. Vacation Bible School has a $2,000 budget. A volunteer asks for $428.15 for craft supplies. A request tells you what someone needs. Approval is the moment you promise the money.

### Try it

Open [the local demo](http://127.0.0.1:5186). If it has stopped, open this folder in VS Code, open its terminal and run `./dev run`. Use Control+C to stop it. Restarting restores the example.

1. Open [the budget as JSON](http://127.0.0.1:5186/api/budget) in a second tab. Notice the pending request and the $2,000 available.
2. Approve craft supplies. Refresh the JSON. The $428.15 is now reserved and $1,571.85 remains.
3. Request $1,571.86 for transportation. Predict what will happen before you click Approve. The request can be submitted, but approving it would exceed the budget by one cent.
4. Decline that request. Submit and approve $1,571.85 instead. The available amount should be exactly zero.

### Follow one click through the C# code

1. In [Program.cs](Api/Program.cs), find `app.MapPost("/api/requests/{id:int}/decision", ...)`. It's the ASP.NET Core equivalent of Express's `app.post`. The route supplies the integer ID, JSON supplies the decision, and dependency injection supplies the shared Budget object registered at startup.
2. In [Budget.cs](Api/Budget.cs), read `Decide` from top to bottom. What happens when the same approval arrives twice? The first request changes the stored record. The retry finds the requested status already set and returns immediately.
3. Find `Reserved`. LINQ's `Where` works like JavaScript's `filter`. Then `Sum` adds the approved amounts. The available balance comes from this calculation every time. The `m` in `428.15m` tells C# this literal is a decimal.
4. In [BudgetTests.cs](Tests/BudgetTests.cs), read the first test and run `./dev test` from this folder. The test calls the C# class directly. You can run it with the website stopped.

### Your first edit

Change the starting budget in Program.cs from `2000.00m` to `2500.00m`. Predict the new available amount after approval, then restart and check. Why do all nine tests still pass? Look for where each test constructs its own budget.

For a second exercise, write a test that submits two different requests for the same amount and approves both. A retry of one request and a second legitimate request should behave differently.

### Scope and next step

This is a single local practice budget. Use fictional data only. Anyone with access to the demo can act as both requester and reviewer. No money moves. There is no authentication, durable audit log, database, or connection to Preparing Soil. The lock in Budget.cs only coordinates calls inside one process.

The UI uses plain HTML and JavaScript to keep the first lesson focused on C#. The next lesson is to save requests with EF Core and verify that restarting the API preserves decisions. Before supporting multiple servers, move the overspending check and approval into a database transaction and test competing writes.

The Mac launcher uses the workspace-local SDK when available. For a separate checkout, install the .NET 10 SDK, then run `dotnet run --project Api` or `dotnet test Stewardship.slnx`. The first test restore requires NuGet access.
