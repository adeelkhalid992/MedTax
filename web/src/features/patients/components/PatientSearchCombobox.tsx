import { useEffect, useId, useRef, useState } from "react";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Skeleton } from "@/components/ui/skeleton";
import { searchPatients, type Patient } from "../api";
import { PatientRegisterFormFields } from "./PatientRegisterFormFields";

export type PatientSearchComboboxProps = {
  selected: Patient | null;
  onSelect: (patient: Patient | null) => void;
  inputId?: string;
  inputRef?: React.RefObject<HTMLInputElement | null>;
  label?: string;
  enableInlineRegister?: boolean;
  onRequestRegisterDialog?: (prefillName: string) => void;
};

function looksLikeMrNumber(q: string) {
  return /^mr/i.test(q.trim());
}

function prefillNameFromQuery(query: string): string {
  const q = query.trim();
  if (!q || looksLikeMrNumber(q)) return "";
  return q;
}

export function PatientSearchCombobox({
  selected,
  onSelect,
  inputId,
  inputRef: externalInputRef,
  label = "Patient",
  enableInlineRegister = false,
  onRequestRegisterDialog,
}: PatientSearchComboboxProps) {
  const generatedId = useId();
  const searchId = inputId ?? generatedId;
  const internalRef = useRef<HTMLInputElement>(null);
  const inputRef = externalInputRef ?? internalRef;

  const [query, setQuery] = useState("");
  const [results, setResults] = useState<Patient[]>([]);
  const [searching, setSearching] = useState(false);
  const [showQuickRegister, setShowQuickRegister] = useState(false);

  useEffect(() => {
    if (selected) {
      setQuery(`${selected.mrNumber} — ${selected.name}`);
      setResults([]);
      setShowQuickRegister(false);
    }
  }, [selected?.id]);

  useEffect(() => {
    if (selected && query.startsWith(`${selected.mrNumber}`)) return;

    if (query.trim().length < 2) {
      setResults([]);
      setSearching(false);
      setShowQuickRegister(false);
      return;
    }

    setSearching(true);
    const handle = window.setTimeout(() => {
      void searchPatients(query)
        .then((list) => {
          setResults(list);
          const noMatch = list.length === 0;
          setShowQuickRegister(enableInlineRegister && noMatch);
        })
        .catch(() => {
          setResults([]);
          setShowQuickRegister(false);
        })
        .finally(() => setSearching(false));
    }, 300);
    return () => window.clearTimeout(handle);
  }, [query, selected, enableInlineRegister]);

  function pick(p: Patient) {
    onSelect(p);
    setQuery(`${p.mrNumber} — ${p.name}`);
    setResults([]);
    setShowQuickRegister(false);
  }

  function clearSelection() {
    onSelect(null);
    setQuery("");
    setResults([]);
    setShowQuickRegister(false);
    inputRef.current?.focus();
  }

  const showDropdown = results.length > 0 && !selected;

  return (
    <div className="grid gap-2">
      <Label htmlFor={searchId}>{label}</Label>
      <div className="relative">
        <Input
          ref={inputRef}
          id={searchId}
          type="search"
          placeholder="Name or MR# (min 2 characters)"
          value={query}
          onChange={(e) => {
            setQuery(e.target.value);
            if (selected) onSelect(null);
          }}
          autoComplete="off"
        />
        {selected ? (
          <Button
            type="button"
            variant="ghost"
            size="sm"
            className="absolute top-1 right-1 h-7 px-2 text-xs"
            onClick={clearSelection}
          >
            Clear
          </Button>
        ) : null}
      </div>

      {searching ? <Skeleton className="h-10 w-full" /> : null}

      {showDropdown ? (
        <ul className="max-h-48 overflow-y-auto rounded-lg border bg-popover text-sm shadow-sm">
          {results.map((p) => (
            <li key={p.id}>
              <button
                type="button"
                className="flex w-full flex-col items-start px-3 py-2 text-left hover:bg-muted/80"
                onClick={() => pick(p)}
              >
                <span className="font-medium">{p.name}</span>
                <span className="text-xs text-muted-foreground">
                  {p.mrNumber} · {p.province}
                </span>
              </button>
            </li>
          ))}
        </ul>
      ) : null}

      {selected ? (
        <p className="text-sm text-muted-foreground">
          Billing for <strong className="text-foreground">{selected.name}</strong> — provincial tax uses{" "}
          <strong className="text-foreground">{selected.province}</strong>
        </p>
      ) : null}

      {!searching && query.trim().length >= 2 && results.length === 0 && !selected ? (
        <Alert>
          <AlertDescription className="flex flex-wrap items-center gap-2">
            No patient found.
            {onRequestRegisterDialog ? (
              <Button
                type="button"
                size="sm"
                variant="outline"
                onClick={() => onRequestRegisterDialog(prefillNameFromQuery(query))}
              >
                Register patient
              </Button>
            ) : null}
          </AlertDescription>
        </Alert>
      ) : null}

      {showQuickRegister ? (
        <div className="rounded-lg border bg-muted/30 p-4">
          <p className="mb-3 text-sm font-medium">Quick register walk-in</p>
          <PatientRegisterFormFields
            idPrefix="inline-reg"
            initialName={prefillNameFromQuery(query)}
            submitLabel="Create & continue"
            compact
            onCancel={() => setShowQuickRegister(false)}
            onRegistered={(p) => pick(p)}
          />
        </div>
      ) : null}
    </div>
  );
}