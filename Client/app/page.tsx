"use client";

import { useEffect, useRef, useState } from "react";
import Image from "next/image";
import {
  ArrowRight, BookOpen, Check, ChevronRight, Church, CircleAlert, CircleCheck,
  Clock3, Plus, ReceiptText, RefreshCw, Search, X,
} from "lucide-react";
import { ApiError, type Budget, cents, decide, type Expense, getBudget, money, submitRequest } from "./budget";
import { Modal, RequestForm, Review, Guide } from "./dialogs";
import { hasSession, live, signIn, signOut } from "./identity";

const churchName = "Grace Community Church";
const filters = ["All", "Pending", "Approved", "Declined"] as const;
type Filter = (typeof filters)[number];
type Dialog = "new" | "guide" | Expense;
type Notice = { message: string; error?: boolean };

function Overview({ budget }: { budget: Budget }) {
  const percent = (budget.available / budget.limit) * 100;
  return (
    <section className="overview" aria-label="Budget summary">
      <div className="figures">
        <p>Available budget</p>
        <strong className="balance">{money(budget.available)}</strong>
        <div className="bar" role="meter" aria-label="Available budget" aria-valuemin={0}
          aria-valuenow={budget.available} aria-valuemax={budget.limit}>
          <div style={{ width: percent + "%" }} />
        </div>
        <div className="totals">
          <span>Reserved <b>{money(budget.reserved)}</b></span>
          <span>Total <b>{money(budget.limit)}</b></span>
        </div>
      </div>
    </section>
  );
}

export default function Home() {
  const [signedIn, setSignedIn] = useState(!live);
  const [busy, setBusy] = useState(live);
  const [error, setError] = useState("");
  useEffect(() => {
    if (live) void hasSession().then(setSignedIn)
      .catch(() => setError("Couldn’t initialize Microsoft sign-in. Refresh to retry."))
      .finally(() => setBusy(false));
  }, []);
  if (signedIn) return <Dashboard />;
  return <main className="wrap signin">
    <section>
      <Image src="/seal.png" alt="Preparing Soil" width={62} height={62} unoptimized />
      <p className="eyebrow">Preparing Soil</p>
      <h1>Stewardship</h1>
      <p>Sign in with the authorized Microsoft account to review the Vacation Bible School budget.</p>
      <button className="primary" disabled={busy} onClick={async () => {
        setBusy(true);
        setError("");
        try { await signIn(); setSignedIn(true); }
        catch { setError("Sign-in didn’t complete. Allow pop-ups and try the authorized account."); }
        finally { setBusy(false); }
      }}>{busy ? "Connecting…" : "Sign in with Microsoft"} <ArrowRight size={17} /></button>
      {error && <p role="alert">{error}</p>}
    </section>
  </main>;
}

function Dashboard() {
  const [budget, setBudget] = useState<Budget>();
  const [dialog, setDialog] = useState<Dialog>();
  const [filter, setFilter] = useState<Filter>("All");
  const [search, setSearch] = useState("");
  const [busy, setBusy] = useState(true);
  const [stale, setStale] = useState(false);
  const [denied, setDenied] = useState(false);
  const [notice, setNotice] = useState<Notice>();
  const [formError, setFormError] = useState("");
  const inFlight = useRef(false);

  async function refresh() {
    if (inFlight.current) return;
    inFlight.current = true;
    setBusy(true);
    setNotice(undefined);
    try {
      await readLatest();
    } finally {
      inFlight.current = false;
      setBusy(false);
    }
  }

  async function readLatest() {
    try {
      setBudget(await getBudget());
      setStale(false);
    } catch (error) {
      if (error instanceof ApiError && [401, 403].includes(error.status)) {
        setBudget(undefined);
        setDenied(true);
      }
      setStale(true);
    }
  }

  useEffect(() => { void refresh(); }, []);

  function open(next: Dialog) {
    setFormError("");
    setDialog(next);
  }

  function clearFilters() {
    setFilter("All");
    setSearch("");
  }

  // A write may succeed even if the subsequent read fails. Block further
  // decisions on stale data and offer a refresh instead of resending the POST.
  async function save(write: () => Promise<string>) {
    if (inFlight.current) return;
    inFlight.current = true;
    setBusy(true);
    setFormError("");
    setNotice(undefined);
    try {
      const message = await write();
      clearFilters();
      setNotice({ message });
      setDialog(undefined);
      await readLatest();
    } catch (error) {
      if (error instanceof ApiError && error.status === 400) {
        setFormError(error.message);
        return;
      }
      const message = error instanceof ApiError && [404, 409].includes(error.status)
        ? error.message : "Couldn’t confirm the change. Check the request list before trying again.";
      setNotice({ message, error: true });
      setDialog(undefined);
      await readLatest();
    } finally {
      inFlight.current = false;
      setBusy(false);
    }
  }

  const items = budget?.requests ?? [];
  if (denied) return <main className="wrap signin"><section>
    <h1>Access restricted</h1>
    <p>This account can’t access the demo budget.</p>
    <button className="primary" onClick={signOut}>Use another account</button>
  </section></main>;
  const pending = items.filter(item => item.status === "Pending");
  const pendingTotal = pending.reduce((sum, item) => sum + cents(item.amount), 0) / 100;
  const query = search.trim().toLowerCase();
  const shown = items.filter(item =>
    (filter === "All" || item.status === filter) &&
    item.purpose.toLowerCase().includes(query)
  ).reverse();

  return <>
    <header>
      <div className="wrap topbar">
        <div className="brand">
          <Image src="/seal.png" alt="" width={45} height={45} unoptimized />
          <div>Stewardship<small>by Preparing Soil</small></div>
        </div>
        <div className="context">
          {live && <button className="guide-link signout" onClick={signOut}>Sign out</button>}
          <button className="guide-link" disabled={busy} onClick={() => open("guide")}>
            <BookOpen size={17} /> Demo guide
          </button>
          <span className="church"><Church size={18} /> {churchName}</span>
        </div>
      </div>
    </header>

    <main className="wrap">
      <div className="heading">
        <div>
          <span className="eyebrow">Ministry budget</span>
          <span className="mobile-church">{churchName}</span>
          <h1>Vacation Bible School</h1>
        </div>
        <div className="actions">
          <button className="icon outline" aria-label="Refresh budget" title="Refresh budget"
            onClick={refresh} disabled={busy}>
            <RefreshCw size={17} className={busy ? "spin" : ""} />
          </button>
          <button className="primary" disabled={busy || !budget || stale} onClick={() => open("new")}>
            <Plus size={18} /> New request
          </button>
        </div>
      </div>
      {stale && <div role="alert" className="message error">
        <CircleAlert size={19} />
        <div><strong>{budget ? "This budget may be out of date." : "Budget service unavailable."}</strong>
          {live ? " Azure SQL may be waking up. Retry in a minute or sign in again." :
            <> Start the local API with <code>./dev run</code> and refresh.</>}</div>
        <button onClick={refresh} disabled={busy}>Retry</button>
      </div>}
      {!budget && busy && <p role="status">Loading the budget…</p>}
      {budget && <>
        <Overview budget={budget} />
        {notice && <div role={notice.error ? "alert" : "status"} className={"message " + (notice.error ? "error" : "")}>
          {notice.error ? <CircleAlert size={19} /> : <CircleCheck size={19} />}
          {notice.message}
          <button className="icon" aria-label="Dismiss message" onClick={() => setNotice(undefined)}><X size={17} /></button>
        </div>}

        <section className="requests" aria-label="Expense requests">
          <div className="section-title">
            <h2>Expense requests</h2>
            <span className="pending-total"><Clock3 size={16} />
              {pending.length ? money(pendingTotal) + " pending review" : "All requests reviewed"}
            </span>
          </div>
          <div className="card">
            <div className="toolbar">
              <div className="filters" role="group" aria-label="Filter by status">
                {filters.map(name => <button key={name} aria-pressed={name === filter}
                  onClick={() => setFilter(name)}>
                  {name}{name === "Pending" && pending.length > 0 && <span>{pending.length}</span>}
                </button>)}
              </div>
              <label className="search"><Search size={16} />
                <input type="search" aria-label="Search requests" placeholder="Search requests"
                  value={search} onChange={e => setSearch(e.target.value)} />
              </label>
            </div>
            <div className="columns labels" aria-hidden="true">
              <span>Purpose</span><span>Status</span><span>Amount</span><span />
            </div>
            {shown.map(item => {
              const reviewable = item.status === "Pending";
              return <button className="columns row" key={item.id} onClick={() => open(item)}
                disabled={busy || stale}>
                <span className="purpose">
                  <span className="receipt"><ReceiptText size={20} /></span>
                  <span>{item.purpose}<small>REQ-{String(item.id).padStart(3, "0")}</small></span>
                </span>
                <span className={"status " + item.status}>
                  {reviewable ? <Clock3 size={14} /> : item.status === "Approved" ? <Check size={14} /> : <X size={14} />}
                  {item.status}
                </span>
                <span className="amount">{money(item.amount)}</span>
                <span className="review-link">{reviewable ? "Review" : "Details"}
                  {reviewable ? <ArrowRight size={16} /> : <ChevronRight size={16} />}</span>
              </button>;
            })}
            {!shown.length && <div className="empty">
              <p>{items.length ? "No requests match these filters." : "No expenses requested yet."}</p>
              {items.length > 0 && <button className="outline" onClick={clearFilters}>Clear filters</button>}
            </div>}
          </div>
        </section>
      </>}
      <footer>Fictional demo data <span>·</span> Approvals reserve funds. No money moves.</footer>
    </main>

    {dialog && <Modal busy={busy} close={() => setDialog(undefined)}
      title={dialog === "new" ? "New request" : dialog === "guide" ? "Demo guide" :
        dialog.status === "Pending" ? "Review request" : "Request details"}>
      {dialog === "guide" ? <Guide /> : dialog === "new" ?
        <RequestForm busy={busy} error={formError} onSubmit={(purpose, amount) =>
          save(async () => {
            await submitRequest(purpose, amount);
            return purpose + " submitted for review.";
          })} /> : budget &&
        <Review item={dialog} available={budget.available} busy={busy} error={formError}
          onDecide={approve => save(async () => {
            const outcome = await decide(dialog.id, approve, budget.version);
            return outcome + " — " + dialog.purpose;
          })} />}
    </Modal>}
  </>;
}
