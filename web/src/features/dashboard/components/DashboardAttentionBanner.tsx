import { Alert, AlertDescription } from "@/components/ui/alert";

type Props = {
  attentionCount: number;
};

export function DashboardAttentionBanner({ attentionCount }: Props) {
  if (attentionCount <= 0) return null;
  return (
    <Alert variant="destructive" className="border-destructive/30 bg-destructive/5">
      <AlertDescription className="text-destructive">
        <strong>
          {attentionCount} item{attentionCount === 1 ? "" : "s"} need attention
        </strong>{" "}
        before this period can close.
      </AlertDescription>
    </Alert>
  );
}