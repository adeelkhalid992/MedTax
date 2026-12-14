import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { FBR_STATUS_DETAIL } from "../constants/fiscalStatusLabels";
import type { CreatedInvoiceSummary } from "../types/newInvoicePage";

type BillingCreatedBannerProps = {
  result: CreatedInvoiceSummary;
  waitingForWorker: boolean;
  onViewReceipt: () => void;
};

export function BillingCreatedBanner({
  result,
  waitingForWorker,
  onViewReceipt,
}: BillingCreatedBannerProps) {
  return (
    <Alert className="border-success/30 bg-success/10">
      <AlertTitle>Invoice created</AlertTitle>
      <AlertDescription className="space-y-2">
        <p>
          <strong>{result.invoiceNumber}</strong> — FBR:{" "}
          {FBR_STATUS_DETAIL[result.fiscalStatus] ?? result.fiscalStatus}
        </p>
        {result.fbrIrn ? <p className="text-sm">IRN: {result.fbrIrn}</p> : null}
        {waitingForWorker ? (
          <p className="text-xs text-muted-foreground">
            Waiting for worker… start the Workers project if status stays pending.
          </p>
        ) : null}
        <Button type="button" size="sm" variant="outline" onClick={onViewReceipt}>
          View receipt
        </Button>
      </AlertDescription>
    </Alert>
  );
}