# AI-assisted development

Jonathan Belloit is using this project to learn C# and ASP.NET Core from a background in React, TypeScript and Express. OpenAI Codex helped generate the initial prototype, tests and documentation and explain how the pieces work together.

The first commit imports an existing local demo. The [reservation record](docs/decisions/001-reservations.md) explains that implementation after the fact. The history starts at import, so it does not establish which parts of the original demo were written test-first.

During a design discussion, Jonathan identified a distinction between rejecting a purchase and rejecting its price. He chose to require a reason for declines and allow an optional comment on approvals. Codex drafted the [decision record](docs/decisions/002-decision-reasons.md) from that discussion. The code does not enforce this rule yet.

For future changes, the aim is to record the business question, compare alternatives, specify an example that could disprove the proposed behavior and keep tests close to the implementation. Open questions stay visible until a decision is made.
