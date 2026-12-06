import { useState } from "react";
import { OPS_DOCS } from "../opsDocs";
import { OpsMarkdown } from "./OpsMarkdown";

export function HelpPage() {
  const [docId, setDocId] = useState(OPS_DOCS[0]?.id ?? "");

  const doc = OPS_DOCS.find((d) => d.id === docId) ?? OPS_DOCS[0];

  return (
    <div style={{ display: "grid", gap: 16 }}>
      <header>
        <h2 style={{ margin: 0 }}>Help &amp; operations</h2>
        <p style={{ margin: "6px 0 0", color: "#666", fontSize: 14 }}>
          Runbooks shipped with the solution under <code>docs/operations/</code>. Select a topic below.
        </p>
      </header>
      <div
        style={{
          display: "grid",
          gridTemplateColumns: "minmax(180px, 240px) 1fr",
          gap: 16,
          alignItems: "start",
        }}
      >
        <nav style={{ display: "grid", gap: 6 }}>
          {OPS_DOCS.map((item) => (
            <button
              key={item.id}
              type="button"
              onClick={() => setDocId(item.id)}
              style={{
                textAlign: "left",
                padding: "8px 10px",
                borderRadius: 6,
                border: item.id === doc?.id ? "1px solid #3b6ea8" : "1px solid #e0e0e0",
                background: item.id === doc?.id ? "#eef4fb" : "#fafafa",
                cursor: "pointer",
                fontSize: 14,
              }}
            >
              {item.title}
            </button>
          ))}
        </nav>
        {doc && (
          <article
            style={{
              padding: 16,
              borderRadius: 8,
              border: "1px solid #e0e0e0",
              background: "#fff",
              maxHeight: "70vh",
              overflow: "auto",
            }}
          >
            <p style={{ margin: "0 0 16px", fontSize: 12, color: "#888" }}>{doc.path}</p>
            <OpsMarkdown content={doc.body} />
          </article>
        )}
      </div>
    </div>
  );
}