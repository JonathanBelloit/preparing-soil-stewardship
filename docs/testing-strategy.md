# What the tests prove

Run `./dev test` or `dotnet test Stewardship.slnx` from the repository root. The [tests](../Tests/BudgetTests.cs) use isolated budgets or call the rule directly. No running server or database is needed.

| Scenario | Expected behavior | Cases |
| --- | --- | ---: |
| Pending request and repeated approval | One reservation of $428.15 | 1 |
| Decline followed by approval | Final decision stands and funds remain available | 1 |
| Exact balance and a penny over | Last cent succeeds, excess stays pending | 1 |
| Invalid input | Reject blank purpose, zero, negative, fractional cent or amount above the limit | 5 |
| Two $60 approvals against $100 | One succeeds and $40 remains | 1 |
| Insufficient funds after an earlier approval | Keep the new request pending and $25 available | 1 |
| Evaluate a single expense | Evaluate exact funds, shortfall and decline without changing the input | 1 |
| Retry at zero and attempt reversal | Return Approved again, reject reversal | 1 |
| Repeated decline with insufficient funds | Preserve the remaining balance | 1 |
| Missing request ID | Leave the existing pending request and balance unchanged | 1 |
| Presenter policy | Accept the expected claims and reject a different tenant, account, client or scope | 5 |

The concurrency test schedules two tasks. Their execution may overlap, but the test does not force a particular interleaving. The shared lock in [Budget.Decide](../Api/Budget.cs) is what protects the critical section.

## Next test ideas

- Approve two different requests of the same amount with enough funds for both. This distinguishes a genuine second expense from a retry.
- Check the [proposed decline rule](decisions/002-decision-reasons.md) before implementing it.
- Exercise the HTTP endpoints to verify response codes and read back the stored state after a rejected decision.

The 19 cases cover domain behavior and the [presenter policy](../Tests/PresenterTests.cs). They use synthetic claims. Check real sign-in, token validation, persistent data and competing SQL writes separately.
