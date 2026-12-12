import { useState } from "react";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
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
      className="flex flex-wrap items-end gap-3"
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
      <div className="min-w-[200px] flex-1 space-y-1.5">
        <Label htmlFor="invoice-lookup">Invoice number</Label>
        <Input
          id="invoice-lookup"
          type="search"
          value={invoiceNumber}
          onChange={(e) => setInvoiceNumber(e.target.value)}
          placeholder="e.g. INV-20251205-0001"
        />
      </div>
      <Button type="submit" disabled={busy}>
        {busy ? "Looking…" : "Open"}
      </Button>
      {error ? (
        <Alert variant="destructive" className="w-full">
          <AlertDescription>{error}</AlertDescription>
        </Alert>
      ) : null}
    </form>
  );
}