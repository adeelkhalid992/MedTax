import { useState } from "react";
import { ProvinceDistrictFields } from "@/components/ProvinceDistrictFields";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { formatCnicInput, isValidCnic, FORM_HINTS } from "@/lib/validation/fieldLimits";
import { registerPatient, type Patient } from "../api";

type Props = {
  onRegistered?: () => void;
  onBillPatient?: (patient: Patient) => void;
};

export function PatientRegisterForm({ onRegistered, onBillPatient }: Props) {
  const [name, setName] = useState("");
  const [cnic, setCnic] = useState("");
  const [province, setProvince] = useState("Punjab");
  const [district, setDistrict] = useState("");
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [lastRegistered, setLastRegistered] = useState<Patient | null>(null);

  async function onSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError("");
    if (!district) {
      setError("Select a district");
      return;
    }
    if (cnic && !isValidCnic(cnic)) {
      setError("Invalid CNIC");
      return;
    }
    setBusy(true);
    try {
      const p = await registerPatient({
        name,
        cnic: cnic || undefined,
        province,
        district,
      });
      setMessage(`Registered ${p.mrNumber}`);
      setLastRegistered(p);
      setDistrict("");
      onRegistered?.();
    } catch {
      setError("Registration failed. Check province, district, and required fields.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <form onSubmit={onSubmit} className="grid max-w-md gap-4">
      <h2 className="text-lg font-semibold">Patient Registration</h2>
      <div className="grid gap-2">
        <Label htmlFor="patient-name">Name *</Label>
        <Input
          id="patient-name"
          placeholder="Full Name"
          value={name}
          onChange={(e) => setName(e.target.value)}
          required
        />
      </div>
      <div className="grid gap-2">
        <Label htmlFor="patient-cnic">CNIC</Label>
        <Input
          id="patient-cnic"
          placeholder={FORM_HINTS.cnic}
          value={cnic}
          onChange={(e) => setCnic(formatCnicInput(e.target.value))}
        />
      </div>
      <ProvinceDistrictFields
        province={province}
        district={district}
        onProvinceChange={setProvince}
        onDistrictChange={setDistrict}
        disabled={busy}
      />
      <Button type="submit" disabled={busy}>
        {busy ? "Registering…" : "Register Patient"}
      </Button>
      {error ? <p className="text-sm text-destructive">{error}</p> : null}
      {message ? (
        <p className="text-sm text-muted-foreground">
          {message}
          {lastRegistered && onBillPatient ? (
            <>
              {" "}
              <Button type="button" variant="link" className="h-auto p-0" onClick={() => onBillPatient(lastRegistered)}>
                Bill now
              </Button>
            </>
          ) : null}
        </p>
      ) : null}
    </form>
  );
}