# What the tests prove

Run `./dev test` or `dotnet test Stewardship.slnx` from the repository root. Each [test](../Tests/BudgetTests.cs) creates a fresh budget. No running server or database is needed.

| Scenario | Expected behavior | Cases |
| --- | --- | ---: |
| Pending request and repeated approval | One reservation of $428.15 | 1 |
| Decline followed by approval | Final decision stands and funds remain available | 1 |
| Exact balance and a penny over | Last cent succeeds, excess stays pending | 1 |
| Invalid input | Reject blank purpose, zero, negative, fractional cent or amount above the limit | 5 |
| Two $60 approvals against $100 | One succeeds and $40 remains | 1 |

The concurrency test schedules two tasks. Their execution may overlap, but the test does not force a particular interleaving. The shared lock in [Budget.Decide](../Api/Budget.cs) is what protects the critical section.

## Next test ideas

- Approve two different requests of the same amount with enough funds for both. This distinguishes a genuine second expense from a retry.
- Check the [proposed decline rule](decisions/002-decision-reasons.md) before implementing it.
- Exercise the HTTP endpoints to verify response codes and read back the stored state after a rejected decision.

The current suite covers domain behavior only. It cannot establish guarantees about browser behavior, persistent data or separation between organizations.
