# Preparing Soil Stewardship

A volunteer asks for $428.15 in craft supplies. Does the treasurer still have the full $2,000 Vacation Bible School budget available?

Yes, until the treasurer approves the request. Approval reserves the money. A repeated approval leaves the same $1,571.85 available. A decline leaves the request on record without reserving anything.

This standalone learning project uses C#, .NET 10, ASP.NET Core Minimal APIs and xUnit. A small HTML and JavaScript page lets you try the workflow.

## Hosted demo

The Vercel dashboard signs one authorized presenter in with Microsoft Entra. The .NET API runs on Azure App Service and uses its managed identity to access Azure SQL. Budget decisions persist after signing out and restarting. See [the hosted approval flow](docs/architecture.md#hosted-approval). Use fictional data only.

## Offline interview demo

On the prepared Mac, run `./dev demo` from this repository. Open [the React dashboard](http://127.0.0.1:3016) and use **Demo guide**. The [backup HTML page](http://127.0.0.1:5187) and [budget JSON](http://127.0.0.1:5187/api/budget) share this session. Press Ctrl+C, rerun the command and refresh to start over. The demo uses the installed dependencies and needs no Azure sign-in.

## Run the development API separately

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). The first test run needs access to NuGet. From the repository root, run the tests and then start the API.

```sh
dotnet test Stewardship.slnx
dotnet run --project Api
```

On macOS or Linux, `./dev test` and `./dev run` provide the same workflow. The launcher can also use an SDK installed under an ignored `.dotnet/` directory.

## Try to overspend by one cent

Open the [demo](http://127.0.0.1:5186) and the [budget JSON](http://127.0.0.1:5186/api/budget). Refresh the JSON after each action.

| Action | Reserved | Available |
| --- | ---: | ---: |
| Start with a pending craft supplies request | $0.00 | $2,000.00 |
| Approve craft supplies | $428.15 | $1,571.85 |
| Submit a request for $1,571.86 and try to approve it | $428.15 | $1,571.85 |
| Decline that pending request, then submit and approve $1,571.85 | $2,000.00 | $0.00 |

The over-budget approval returns HTTP 409 and leaves the request pending. Stop the server with Ctrl+C. Restarting resets the demo.

## Review the engineering decisions

- [Follow an approval](docs/architecture.md) from the browser through the HTTP handler to the budget.
- [Why derive the balance?](docs/decisions/001-reservations.md) See how retries and competing approvals affect available funds.
- [Why keep declined requests?](docs/decisions/002-decision-reasons.md) Review the business rule for decision reasons, which still needs implementation.
- [What the tests cover](docs/testing-strategy.md) explains the cases and the gaps.
- [Learning walkthrough](docs/lesson-1.md) connects the C# code to Express and JavaScript.
- [AI-assisted development](AI-DEVELOPMENT.md) describes how the prototype and decision records were developed.

## Scope

The offline demo shares an in-memory budget and resets on restart. The separate development church endpoints use EF Core and Azure SQL. The hosted demo supports a single presenter and a single budget. Neither version implements multi-church permissions, a durable audit history or payments.
