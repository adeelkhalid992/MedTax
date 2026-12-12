import { useCallback, useEffect, useRef, useState } from "react";
import { PageHeader } from "@/components/PageHeader";
import { EmptyState } from "@/components/EmptyState";
import { PatientsListSkeleton } from "@/components/skeletons/PatientsListSkeleton";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { fetchRecentPatients, searchPatients, type Patient } from "../api";
import { PatientBillingHistoryPanel } from "./PatientBillingHistoryPanel";
import { PatientRegisterSheet } from "./PatientRegisterSheet";

type Props = {
  onBillPatient?: (patient: Patient) => void;
};

export function PatientsPage({ onBillPatient }: Props) {
  const registerTriggerRef = useRef<HTMLButtonElement>(null);
  const [query, setQuery] = useState("");
  const [results, setResults] = useState<Patient[]>([]);
  const [recent, setRecent] = useState<Patient[]>([]);
  const [error, setError] = useState("");
  const [loadingRecent, setLoadingRecent] = useState(true);
  const [searching, setSearching] = useState(false);
  const [refreshToken, setRefreshToken] = useState(0);
  const [historyPatient, setHistoryPatient] = useState<Patient | null>(null);
  const [registerOpen, setRegisterOpen] = useState(false);

  const loadRecent = useCallback(() => {
    setLoadingRecent(true);
    void fetchRecentPatients(20)
      .then(setRecent)
      .catch(() => setRecent([]))
      .finally(() => setLoadingRecent(false));
  }, []);

  useEffect(() => {
    loadRecent();
  }, [loadRecent, refreshToken]);

  useEffect(() => {
    if (query.trim().length < 2) {
      setResults([]);
      setSearching(false);
      return;
    }
    setSearching(true);
    const handle = window.setTimeout(() => {
      void searchPatients(query)
        .then((list) => {
          setResults(list);
          setError("");
        })
        .catch(() => {
          setResults([]);
          setError("Search failed");
        })
        .finally(() => setSearching(false));
    }, 300);
    return () => window.clearTimeout(handle);
  }, [query]);

  const rows = query.trim().length >= 2 ? results : recent;
  const title = query.trim().length >= 2 ? "Search Results" : "Recent Patients";
  const showSkeleton = query.trim().length < 2 && loadingRecent && recent.length === 0;

  return (
    <div className="mx-auto grid max-w-3xl gap-6">
      <PageHeader
        title="Patients"
        description="Find a patient to bill or view history."
        primaryAction={
          <Button ref={registerTriggerRef} type="button" onClick={() => setRegisterOpen(true)}>
            Register patient
          </Button>
        }
      />

      <PatientRegisterSheet
        open={registerOpen}
        onOpenChange={setRegisterOpen}
        returnFocusRef={registerTriggerRef}
        onRegistered={() => setRefreshToken((n) => n + 1)}
        onBillPatient={onBillPatient}
      />

      <Card>
        <CardHeader>
          <CardTitle>Find patients</CardTitle>
        </CardHeader>
        <CardContent className="space-y-4">
          <Input
            type="search"
            placeholder="Name or MR number (min 2 characters)"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            className="max-w-md"
          />
          {error ? (
            <Alert variant="destructive">
              <AlertDescription>{error}</AlertDescription>
            </Alert>
          ) : null}
          {showSkeleton || searching ? (
            <PatientsListSkeleton />
          ) : (
            <>
              <h3 className="text-sm font-medium">{title}</h3>
              {rows.length === 0 ? (
                <EmptyState
                  title={query.trim().length >= 2 ? "No matches" : "No patients yet"}
                  description={
                    query.trim().length >= 2
                      ? "Try a different name or MR number."
                      : "Click Register patient above to add your first patient, then start billing."
                  }
                />
              ) : (
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>MR#</TableHead>
                      <TableHead>Name</TableHead>
                      <TableHead>Province</TableHead>
                      <TableHead className="text-right">Actions</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {rows.map((p) => (
                      <TableRow key={p.id}>
                        <TableCell className="font-mono">{p.mrNumber}</TableCell>
                        <TableCell>{p.name}</TableCell>
                        <TableCell>{p.province}</TableCell>
                        <TableCell className="text-right">
                          <div className="flex justify-end gap-2">
                            <Button type="button" size="sm" variant="outline" onClick={() => setHistoryPatient(p)}>
                              History
                            </Button>
                            {onBillPatient ? (
                              <Button type="button" size="sm" onClick={() => onBillPatient(p)}>
                                Bill
                              </Button>
                            ) : null}
                          </div>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              )}
            </>
          )}
        </CardContent>
      </Card>

      {historyPatient ? (
        <PatientBillingHistoryPanel
          patient={historyPatient}
          onClose={() => setHistoryPatient(null)}
          onBillPatient={onBillPatient}
        />
      ) : null}
    </div>
  );
}