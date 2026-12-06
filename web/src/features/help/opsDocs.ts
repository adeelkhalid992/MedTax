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
    title: "Outbox and workers",
    path: "docs/operations/OUTBOX_AND_WORKERS.md",
    body: outboxWorkers,
  },
  {
    id: "retries",
    title: "FBR & PRA retries",
    path: "docs/operations/FBR_PRA_RETRIES.md",
    body: fbrPraRetries,
  },
  {
    id: "ledger",
    title: "Billing ledger filters",
    path: "docs/operations/LEDGER_REPORTS.md",
    body: ledgerReports,
  },
  {
    id: "pra-credit",
    title: "PRA credit posts",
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