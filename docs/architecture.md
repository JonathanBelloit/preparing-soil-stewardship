# Follow an approval

## Hosted approval

1. The [dashboard](../Client/app/identity.ts) signs the presenter in through Microsoft Entra. MSAL requests a delegated API access token. Next.js forwards the request to App Service, including the bearer token.
2. [LiveDemo](../Api/LiveDemo.cs) validates the token through ASP.NET Core JWT bearer authentication. The presenter policy requires the configured tenant, user object ID, client ID and Budget.Access scope. The server fixes the church and budget for this one-presenter demonstration.
3. The hosted API connects to SQL through its managed identity. The budget read returns the shared version. A new request gets a SQL identity and starts pending. A decision carries the reviewed budget version. A repeated final decision returns its original result. A conflicting reversal returns HTTP 409.
4. For a pending approval, the API checks the reviewed version and sums approved amounts in SQL. It calls the same Budget.EvaluateDecision rule as the local demo. A successful approval changes the expense status and increments the budget version in one SaveChangesAsync call. EF includes the original status and version in the update conditions. A concurrency failure rolls back the change and returns 409 so the reviewer can refresh.

The hosted API requires Demo__Live=true and Demo__TenantId, Demo__OwnerId, Demo__ClientId, Demo__Audience and ConnectionStrings__Stewardship in the host settings. App Service also selects hosted mode through WEBSITE_INSTANCE_ID. The Vercel build needs NEXT_PUBLIC_TENANT_ID, NEXT_PUBLIC_CLIENT_ID, NEXT_PUBLIC_API_ID and STEWARDSHIP_API_ORIGIN. Only public application identifiers belong in the browser. Register each dashboard origin's /auth callback as an SPA redirect.

## Offline approval

For the seeded request, the [browser](../Api/wwwroot/app.js) sends `POST /api/requests/1/decision` with `{"approve":true}`.

1. [Program.cs](../Api/Program.cs) takes the integer ID from the route and the decision from the JSON body. ASP.NET Core supplies the shared `Budget` registered at startup. A missing choice yields HTTP 400. Treating an omitted choice as false would silently decline the request.
2. [Budget.Decide](../Api/Budget.cs) checks the existing request and available funds while holding the same lock. A missing ID yields HTTP 404. A conflicting decision or insufficient funds yields HTTP 409.
3. The API returns the decision as a JSON string on success. The browser fetches `GET /api/budget` again so the displayed totals reflect the server's calculation.

The in-memory store uses a dictionary keyed by expense ID. A missing key leaves all requests untouched. The static `EvaluateDecision` method evaluates one expense and the available funds. A matching retry returns its existing outcome before comparing amounts, even when the original approval reserved the last cent. Only `Decide` updates a pending record, and the lock covers the lookup, evaluation and update. Keeping the rule separate allows a future EF Core store to reuse it.

The budget owns these rules so a caller that uses it directly, including an [xUnit test](../Tests/BudgetTests.cs), gets the same approval behavior as the browser.

## Limits of the local lock

Two application instances would each have their own budget and their own lock. Before sharing a budget across instances, persist the decisions and coordinate approvals for the same budget in the database. Test that design with competing writes on independent connections.

The demo replaces a pending record with its final state. It preserves declined requests while the process runs, but it cannot reconstruct who changed a record or when. A posted financial ledger would need separate rules for history and corrections.
