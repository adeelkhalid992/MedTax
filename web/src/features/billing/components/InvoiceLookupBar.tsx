import { useState } from "react";
import { getBillingByInvoiceNumber } from "../api";

type Props = {
  onFound: (billingId: string) => void;
};

export function InvoiceLookupBar({ onFound }: Props) {
  const [invoiceNumber, setInvoiceNumber] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  return (
    <form
      style={{
        display: "flex",
        flexWrap: "wrap",
        gap: 8,
        alignItems: "end",
        marginBottom: 16,
        padding: 12,
        borderRadius: 8,
        border: "1px solid #e0e0e0",
        background: "#fafafa",
      }}
      onSubmit={(e) => {
        e.preventDefault();
        const term = invoiceNumber.trim();
        if (term.length < 3) {
          setError("Enter at least 3 characters of the invoice number");
          return;
        }
        setBusy(true);
        setError("");
        void getBillingByInvoiceNumber(term)
          .then((d) => {
            onFound(d.id);
            setInvoiceNumber("");
          })
          .catch(() => setError("Invoice not found"))
          .finally(() => setBusy(false));
      }}
    >
      <label style={{ display: "grid", gap: 4, fontSize: 13, flex: "1 1 200px" }}>
        Open invoice by number
        <input
          type="search"
          value={invoiceNumber}
          onChange={(e) => setInvoiceNumber(e.target.value)}
          placeholder="e.g. INV-20251205-0001"
        />
      </label>
      <button type="submit" disabled={busy}>
        {busy ? "Looking…" : "Open"}
      </button>
      {error && <span style={{ color: "crimson", fontSize: 13 }}>{error}</span>}
    </form>
  );
}