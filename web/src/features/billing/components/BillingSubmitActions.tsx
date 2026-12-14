import { Plus, Save, Trash2 } from "lucide-react";
import { Button } from "@/components/ui/button";

type BillingSubmitActionsProps = {
  busy: boolean;
  error: string;
  editingDraft: boolean;
  onSaveDraft: () => void;
  onDeleteDraft: () => void;
  onCreateAndPrint: () => void;
};

export function BillingSubmitActions({
  busy,
  error,
  editingDraft,
  onSaveDraft,
  onDeleteDraft,
  onCreateAndPrint,
}: BillingSubmitActionsProps) {
  return (
    <div className="flex flex-col gap-3">
      <div className="flex flex-wrap gap-2">
        <Button type="submit" disabled={busy}>
          {busy ? null : <Plus className="size-4 shrink-0" aria-hidden />}
          {busy ? "Saving…" : "Create invoice"}
        </Button>
        <Button type="button" variant="outline" disabled={busy} onClick={onCreateAndPrint}>
          {busy ? "Saving…" : "Create and print"}
        </Button>
        <Button type="button" variant="outline" disabled={busy} onClick={onSaveDraft}>
          {busy ? null : <Save className="size-4 shrink-0" aria-hidden />}
          {busy ? "Saving…" : "Save draft"}
        </Button>
        {editingDraft ? (
          <Button
            type="button"
            variant="outline"
            disabled={busy}
            className="text-destructive"
            onClick={() => {
              if (window.confirm("Delete this draft invoice? This cannot be undone.")) {
                void onDeleteDraft();
              }
            }}
          >
            {busy ? null : <Trash2 className="size-4 shrink-0" aria-hidden />}
            Delete draft
          </Button>
        ) : null}
      </div>
      {error ? <p className="text-sm text-destructive">{error}</p> : null}
    </div>
  );
}