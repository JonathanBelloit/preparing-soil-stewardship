export type Expense = {
  id: number;
  purpose: string;
  amount: number;
  status: "Pending" | "Approved" | "Declined";
};

export type Budget = {
  limit: number;
  reserved: number;
  available: number;
  requests: Expense[];
};

const usd = new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" });
export const money = (amount: number) => usd.format(amount);
// Use whole cents for previews. The API makes the final decision with decimal amounts.
export const cents = (amount: number) => Math.round(amount * 100);

export class ApiError extends Error {
  constructor(message: string, readonly status: number) { super(message); }
}

async function request(path: string, data?: object) {
  const response = await fetch(path, data ? {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data),
  } : { cache: "no-store" });
  const body = await response.json().catch(() => null);
  if (!response.ok) {
    throw new ApiError(body?.error || "Couldn’t reach the budget service.", response.status);
  }
  return body;
}

export async function getBudget(): Promise<Budget> {
  const budget = await request("/api/budget");
  if (!Array.isArray(budget?.requests) ||
      ![budget.limit, budget.available, budget.reserved].every(Number.isFinite)) {
    throw new Error("Unexpected budget response.");
  }
  return budget;
}

export function submitRequest(purpose: string, amount: string) {
  // Keep the typed amount intact until ASP.NET Core parses it as a decimal.
  return request("/api/requests", { purpose, amount });
}

export async function decide(id: number, approve: boolean) {
  const body = await request(`/api/requests/${id}/decision`, { approve });
  // The current API returns a JSON string. Also accept the original expense object
  // while the decision endpoint is being refactored.
  const status = typeof body === "string" ? body : body?.status;
  if (status !== (approve ? "Approved" : "Declined")) {
    throw new Error("Unexpected decision response.");
  }
  return status as "Approved" | "Declined";
}
