# Stewardship dashboard

A local Next.js, React and TypeScript client for the ASP.NET Core demo. Grace Community Church is fictional. Anyone using this instance shares one in-memory budget and can act as both requester and reviewer. Use fictional expenses only.

## Hosted mode

The hosted dashboard uses Microsoft sign-in and a presenter-only API backed by Azure SQL. It posts the displayed budget version with decisions. The hosted data persists. See [the hosted approval flow](../docs/architecture.md#hosted-approval) for configuration.

## Run it locally

Use the .NET 10 SDK and Node.js 22 with npm. Open two terminals in the Stewardship repository root.

1. Start the API with `./dev run`.
2. In the other terminal run `cd Client`, then `npm ci` on first setup, and `npm run dev`.

Open [the dashboard](http://127.0.0.1:3016). The original HTML demo remains on port 5186. Restarting the API resets all requests. Refresh the dashboard afterward.

## Walk through one approval

1. Open the browser's Network tab and filter for `api/`. Reload. The dashboard reads `GET /api/budget`. The pending $428.15 request leaves all $2,000 available.
2. Review Craft supplies and approve it. [Review](app/dialogs.tsx) passes the choice to [Dashboard](app/page.tsx). The [API client](app/budget.ts) posts `{"approve":true}` to `/api/requests/1/decision`.
3. [Next.js rewrites](next.config.ts) forward requests to [Program.cs](../Api/Program.cs). [Budget.Decide](../Api/Budget.cs) checks the balance and records the decision under one lock. The current success response is `"Approved"`. The dashboard fetches the budget again and displays $1,571.85 available.
4. Submit Transportation for `1571.86`. Approve it to see HTTP 409. The request stays pending and the available balance stays at $1,571.85. Decline it, then submit and approve a new request for `1571.85`. Check that the balance reaches $0.00.

The preview uses whole cents. Only C# decides whether to reserve funds. If a refresh fails after a write, the dashboard blocks further changes until it can read the latest budget. It never retries a write automatically.

## Checks and boundaries

Run `npm run typecheck` and `npm run build` in Client. Run `./dev test` in the repository root for the C# tests.

The local API defaults to `http://127.0.0.1:5186`. To use another API, set `STEWARDSHIP_API_ORIGIN` before starting development or building. On Vercel the local fallback is disabled. A hosted client needs a reachable backend. Real use would require authentication, permissions, church-level data isolation, durable storage and an audit history.
