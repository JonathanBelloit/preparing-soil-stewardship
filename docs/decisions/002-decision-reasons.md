# 002 · Require a reason for declining a request

**Business rule agreed. Implementation pending.** The current API accepts a decision without a reason.

## What should a volunteer learn from a decline?

“We already have supplies” and “Please resubmit under $300” call for different next steps. Keeping the original purpose, amount and reason lets a future reviewer understand what someone tried to purchase and why it did not proceed.

Reviewers may also need to spot repeated requests. That will require recording requester identity and retaining data across restarts. A reason alone cannot answer who submitted a request.

## Decision

Require a nonblank reason for declines. Allow optional comments on approvals. Requiring a comment on every approval would add work to routine reviews. Making every comment optional would leave volunteers guessing after a decline.

## Proposed checks

Enforce the rule in the budget class so every caller follows it. Give the reviewer feedback in the browser and return HTTP 400 for invalid input at the API.

| Decision | Reason | Expected result |
| --- | --- | --- |
| Approve | Omitted or supplied | Approve if funds are available |
| Decline | Missing, empty or whitespace | Keep the request pending and the balance unchanged |
| Decline | Meaningful explanation | Retain the explanation and leave funds available |

**Open question for review.** If a client repeats a decline with a different explanation, should the API return the original decision or report a conflict?
