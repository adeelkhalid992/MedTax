import { useState } from "react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { OPS_DOCS } from "../opsDocs";
import { OpsMarkdown } from "./OpsMarkdown";

export function HelpPage() {
  const [docId, setDocId] = useState(OPS_DOCS[0]?.id ?? "");

  const doc = OPS_DOCS.find((d) => d.id === docId) ?? OPS_DOCS[0];

  return (
    <div className="space-y-4">
      <p className="text-sm text-muted-foreground">
        Runbooks shipped with the solution under <code>docs/operations/</code>. Select a topic below.
      </p>
      <div className="grid gap-4 lg:grid-cols-[minmax(180px,240px)_1fr]">
        <nav className="flex flex-col gap-1">
          {OPS_DOCS.map((item) => (
            <Button
              key={item.id}
              type="button"
              variant={item.id === doc?.id ? "secondary" : "ghost"}
              className={cn("justify-start", item.id === doc?.id && "border border-primary/30")}
              onClick={() => setDocId(item.id)}
            >
              {item.title}
            </Button>
          ))}
        </nav>
        <Card>
          <CardHeader>
            <CardTitle>{doc?.title}</CardTitle>
            <CardDescription className="font-mono text-xs">{doc?.path}</CardDescription>
          </CardHeader>
          <CardContent>
            <OpsMarkdown content={doc?.body ?? ""} />
          </CardContent>
        </Card>
      </div>
    </div>
  );
}