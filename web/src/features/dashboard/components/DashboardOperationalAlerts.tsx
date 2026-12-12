import { Activity, AlertCircle, CircleCheck } from "lucide-react";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import type { DashboardSummary, WorkerHealth } from "../api";
import { DashboardSectionCard } from "./DashboardSectionCard";

type Props = {
  data: DashboardSummary;
  workerHealth: WorkerHealth | null;
  showWorkerAlert: boolean;
  fbrAlertText: string | null;
  admin: boolean;
  onOpenSettings?: (focus?: "fbr") => void;
};

export function DashboardOperationalAlerts({
  data,
  workerHealth,
  showWorkerAlert,
  fbrAlertText,
  admin,
  onOpenSettings,
}: Props) {
  const showHealthyAlert =
    workerHealth?.reachable && workerHealth.status === "healthy" && data.outboxPendingCount === 0;
  const showFbrAlert = Boolean(fbrAlertText);
  const hasAnything = showWorkerAlert || showHealthyAlert || showFbrAlert;

  if (!hasAnything) return null;

  const accent =
    showWorkerAlert || (showFbrAlert && data.fbrTokenAlert === "expired")
      ? "danger"
      : showFbrAlert
        ? "warning"
        : "success";

  return (
    <DashboardSectionCard
      title="Operational status"
      description="Outbox workers and FBR token readiness."
      icon={<Activity className="h-4 w-4" />}
      accent={accent}
    >
      <div className="space-y-3">
        {showWorkerAlert ? (
          <Alert variant="destructive" className="border-destructive/30 bg-destructive/5">
            <AlertCircle className="h-4 w-4" />
            <AlertTitle>Workers need attention</AlertTitle>
            <AlertDescription>
              {data.outboxPendingCount} outbox message(s) waiting — workers look{" "}
              {workerHealth?.reachable ? workerHealth.status : "offline"}. See Help for runbooks.
            </AlertDescription>
          </Alert>
        ) : null}

        {showHealthyAlert ? (
          <Alert className="border-success/30 bg-success/10 text-success">
            <CircleCheck className="h-4 w-4" />
            <AlertDescription>Outbox workers healthy</AlertDescription>
          </Alert>
        ) : null}

        {showFbrAlert ? (
          <Alert
            variant={data.fbrTokenAlert === "expired" ? "destructive" : "default"}
            className={data.fbrTokenAlert === "expired" ? "border-destructive/30 bg-destructive/5" : undefined}
          >
            <AlertCircle className="h-4 w-4" />
            <AlertTitle>FBR token</AlertTitle>
            <AlertDescription className="flex flex-wrap items-center gap-2">
              <span>{fbrAlertText}</span>
              {admin && onOpenSettings ? (
                <Button type="button" size="sm" variant="outline" onClick={() => onOpenSettings("fbr")}>
                  Open FBR settings
                </Button>
              ) : null}
            </AlertDescription>
          </Alert>
        ) : null}
      </div>
    </DashboardSectionCard>
  );
}