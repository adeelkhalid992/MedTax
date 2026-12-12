import { ShieldCheck } from "lucide-react";
import { ComplianceProgressBar } from "./ComplianceProgressBar";
import { formatMoney } from "../utils/formatMoney";
import { DashboardSectionCard } from "./DashboardSectionCard";

type Props = {
  fiscalPosted: number;
  fiscalDenom: number;
  provincialPosted: number;
  provincialDenom: number;
  provincialTax: number;
};

export function DashboardComplianceCard({
  fiscalPosted,
  fiscalDenom,
  provincialPosted,
  provincialDenom,
  provincialTax,
}: Props) {
  return (
    <DashboardSectionCard
      title="Compliance this period"
      description="Successfully posted vs submitted."
      icon={<ShieldCheck className="h-4 w-4" />}
      accent="success"
      contentClassName="space-y-5"
    >
        <div className="space-y-2">
          <div className="flex justify-between text-sm">
            <span className="font-medium">FBR</span>
            <span className="text-muted-foreground">
              {fiscalPosted} of {fiscalDenom || "—"}
            </span>
          </div>
          <ComplianceProgressBar value={fiscalPosted} max={fiscalDenom} />
        </div>
        <div className="space-y-2">
          <div className="flex justify-between text-sm">
            <span className="font-medium">PRA</span>
            <span className="text-muted-foreground">
              {provincialPosted} of {provincialDenom || "—"}
            </span>
          </div>
          <ComplianceProgressBar value={provincialPosted} max={provincialDenom} />
        </div>
        <div className="flex items-center justify-between border-t pt-4 text-sm">
          <span className="text-muted-foreground">Tax collected</span>
          <span className="text-lg font-semibold">{formatMoney(provincialTax)}</span>
        </div>
    </DashboardSectionCard>
  );
}