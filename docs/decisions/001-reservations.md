# 001 · Derive reserved funds from approved requests

**Implemented in the original prototype.** This record describes the behavior retrospectively.

A volunteer can request more than the remaining funds so the treasurer can review competing proposals. Each individual request must fit within the full budget. Promising funds happens only at approval.

## Decision

[Budget.Reserved](../../Api/Budget.cs) sums approved amounts. Available funds equal the budget limit minus that sum. The demo uses decimal amounts and rejects fractional cents. The volunteer can correct the amount before submitting it again.

A running balance would make reads cheaper, but every change would have to update the request and the total together. Summing a small list on each read keeps the calculation easy to verify. Its cost grows with the number of requests.

## Two ways to approve twice

- **Same ID.** A repeated approval returns the already approved request. Reversing a final decision is disallowed.
- **Different IDs.** Two identical amounts can represent separate purchases. Each must pass the availability check. If two $60 requests compete for $100, only one may succeed.

The lock covers both the check and the state change. Without that boundary, both reviewers could see $100 available before either reservation appeared.

[Tests for retries and competing decisions](../../Tests/BudgetTests.cs) exercise this behavior in one process. Submission retries are a separate issue. Sending the same submission twice creates two requests.
