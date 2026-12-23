import { useEffect, useRef, type ReactNode } from "react";
import { Check, CircleAlert, Plus, X } from "lucide-react";
import { cents, type Expense, money } from "./budget";
import { live } from "./identity";

export function Modal({ title, busy, close, children }: {
  title: string; busy: boolean; close: () => void; children: ReactNode;
}) {
  const ref = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    const dialog = ref.current!;
    dialog.showModal();
    return () => dialog.close();
  }, []);
  return <dialog ref={ref} aria-labelledby="dialog-heading" onCancel={e => {
    e.preventDefault();
    if (!busy) close();
  }}>
    <div className="dialog-title">
      <h2 id="dialog-heading">{title}</h2>
      <button type="button" className="icon" aria-label="Close" disabled={busy} onClick={close}>
        <X size={20} />
      </button>
    </div>
    {children}
  </dialog>;
}

type FormProps = { busy: boolean; error: string };

export function RequestForm({ busy, error, onSubmit }: FormProps & {
  onSubmit: (purpose: string, amount: string) => void;
}) {
  return <form onSubmit={e => {
    e.preventDefault();
    const form = new FormData(e.currentTarget);
    onSubmit(String(form.get("purpose")).trim(), String(form.get("amount")));
  }}>
    <label>Purpose
      <input name="purpose" required maxLength={80} placeholder="e.g. Art supplies"
        pattern=".*\S.*" title="Enter a purpose for this request." />
    </label>
    <label>Amount (USD)
      <span className="currency">$<input name="amount" required inputMode="decimal"
        placeholder="0.00" pattern="[0-9]+([.][0-9]{1,2})?" title="Enter dollars and up to two decimal places." /></span>
    </label>
    <p>Submitting a request leaves the available balance unchanged until approval.</p>
    {error && <p role="alert" className="warning">{error}</p>}
    <button type="submit" className="primary" disabled={busy}><Plus size={18} /> Submit request</button>
  </form>;
}

export function Review({ item, available, busy, error, onDecide }: FormProps & {
  item: Expense; available: number; onDecide: (approve: boolean) => void;
}) {
  const remaining = cents(available) - cents(item.amount);
  return <>
    <p className="summary">{item.purpose}</p>
    <dl>
      <div><dt>Requested</dt><dd>{money(item.amount)}</dd></div>
      <div><dt>Status</dt><dd>{item.status}</dd></div>
      {item.status === "Pending" && <>
        <div><dt>Available now</dt><dd>{money(available)}</dd></div>
        <div><dt>{remaining < 0 ? "Over budget by" : "Available if approved"}</dt>
          <dd className={remaining < 0 ? "warning" : ""}>{money(Math.abs(remaining) / 100)}</dd>
        </div>
      </>}
    </dl>
    {error && <p role="alert" className="warning">{error}</p>}
    {item.status === "Pending" && <>
      {remaining < 0 ?
        <p className="warning"><CircleAlert size={17} /> This exceeds the current balance. The server will check again on approval.</p> :
        <p>Approving reserves funds. Both decisions are final for this request.</p>}
      <div className="decisions">
        <button className="outline" onClick={() => onDecide(false)} disabled={busy}><X size={17} /> Decline</button>
        <button className="primary" onClick={() => onDecide(true)} disabled={busy}><Check size={17} /> Approve</button>
      </div>
    </>}
  </>;
}

export function Guide() {
  return <div className="guide">
    <p>Use fictional expenses only. You can act as both the volunteer and the reviewer.</p>
    <ol>
      <li>On a fresh budget, approve <strong>Craft supplies</strong> for $428.15.</li>
      <li>Request <strong>$1,571.86</strong> for transportation. Try approving it. The API rejects the extra penny and keeps the request pending.</li>
      <li>Decline it, then request and approve <strong>$1,571.85</strong>. Check the remaining balance.</li>
    </ol>
    <p>{live ? "Decisions are saved in Azure SQL. Refresh to see the current balance." :
      "Restart the ASP.NET Core API and refresh this page to reset all demo requests."}</p>
  </div>;
}
