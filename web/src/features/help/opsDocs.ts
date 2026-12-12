import fbrPraRetries from "@repo-docs/operations/FBR_PRA_RETRIES.md?raw";
import githubCi from "@repo-docs/operations/GITHUB_CI.md?raw";
import outboxWorkers from "@repo-docs/operations/OUTBOX_AND_WORKERS.md?raw";
import provincialCredit from "@repo-docs/operations/PROVINCIAL_CREDIT_POST.md?raw";
import ledgerReports from "@repo-docs/operations/LEDGER_REPORTS.md?raw";

export type OpsDoc = {
  id: string;
  title: string;
  path: string;
  body: string;
};

export const OPS_DOCS: OpsDoc[] = [
  {
    id: "outbox",
    title: "Outbox and Workers",
    path: "docs/operations/OUTBOX_AND_WORKERS.md",
    body: outboxWorkers,
  },
  {
    id: "retries",
    title: "FBR & PRA Retries",
    path: "docs/operations/FBR_PRA_RETRIES.md",
    body: fbrPraRetries,
  },
  {
    id: "ledger",
    title: "Billing Ledger Filters",
    path: "docs/operations/LEDGER_REPORTS.md",
    body: ledgerReports,
  },
  {
    id: "pra-credit",
    title: "PRA Credit Posts",
    path: "docs/operations/PROVINCIAL_CREDIT_POST.md",
    body: provincialCredit,
  },
  {
    id: "ci",
    title: "GitHub CI",
    path: "docs/operations/GITHUB_CI.md",
    body: githubCi,
  },
];