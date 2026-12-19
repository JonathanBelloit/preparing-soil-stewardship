# Follow an approval

For the seeded request, the [browser](../Api/wwwroot/app.js) sends `POST /api/requests/1/decision` with `{"approve":true}`.

1. [Program.cs](../Api/Program.cs) takes the integer ID from the route and the decision from the JSON body. ASP.NET Core supplies the shared `Budget` registered at startup. A missing choice yields HTTP 400. Treating an omitted choice as false would silently decline the request.
2. [Budget.Decide](../Api/Budget.cs) checks the existing request and available funds while holding the same lock. A missing ID yields HTTP 404. A conflicting decision or insufficient funds yields HTTP 409.
3. On success the API returns the reviewed expense. The browser fetches `GET /api/budget` again so the displayed totals reflect the server's calculation.

The budget owns these rules so a caller that uses it directly, including an [xUnit test](../Tests/BudgetTests.cs), gets the same approval behavior as the browser.

## Where the design stops working

Two application instances would each have their own budget and their own lock. Before sharing a budget across instances, persist the decisions and coordinate approvals for the same budget in the database. Test that design with competing writes on independent connections.

The demo replaces a pending record with its final state. It preserves declined requests while the process runs, but it cannot reconstruct who changed a record or when. A posted financial ledger would need separate rules for history and corrections.
