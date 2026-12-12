import { useEffect, useState } from "react";
import { ProvinceDistrictFields } from "@/components/ProvinceDistrictFields";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { formatCnicInput, isValidCnic, FORM_HINTS } from "@/lib/validation/fieldLimits";
import { registerPatient, type Patient } from "../api";

export type PatientRegisterFormFieldsProps = {
  idPrefix?: string;
  initialName?: string;
  submitLabel?: string;
  compact?: boolean;
  onRegistered: (patient: Patient) => void;
  onCancel?: () => void;
};

export function PatientRegisterFormFields({
  idPrefix = "reg",
  initialName = "",
  submitLabel = "Register patient",
  compact = false,
  onRegistered,
  onCancel,
}: PatientRegisterFormFieldsProps) {
  const [name, setName] = useState(initialName);
  const [cnic, setCnic] = useState("");
  const [province, setProvince] = useState("Punjab");
  const [district, setDistrict] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (initialName) setName(initialName);
  }, [initialName]);

  async function onSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError("");
    if (!name.trim()) {
      setError("Name is required");
      return;
    }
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
        name: name.trim(),
        cnic: cnic || undefined,
        province,
        district,
      });
      setName(initialName);
      setCnic("");
      setDistrict("");
      onRegistered(p);
    } catch {
      setError("Registration failed. Check province, district, and required fields.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <form onSubmit={onSubmit} className={compact ? "grid gap-3" : "grid gap-4"}>
      <div className="grid gap-2">
        <Label htmlFor={`${idPrefix}-name`}>Name *</Label>
        <Input
          id={`${idPrefix}-name`}
          placeholder="Full name"
          value={name}
          onChange={(e) => setName(e.target.value)}
          required
          disabled={busy}
        />
      </div>
      <div className="grid gap-2">
        <Label htmlFor={`${idPrefix}-cnic`}>CNIC</Label>
        <Input
          id={`${idPrefix}-cnic`}
          placeholder={FORM_HINTS.cnic}
          value={cnic}
          onChange={(e) => setCnic(formatCnicInput(e.target.value))}
          disabled={busy}
        />
      </div>
      <ProvinceDistrictFields
        province={province}
        district={district}
        onProvinceChange={setProvince}
        onDistrictChange={setDistrict}
        disabled={busy}
      />
      <div className="flex flex-wrap gap-2">
        <Button type="submit" disabled={busy}>
          {busy ? "Saving…" : submitLabel}
        </Button>
        {onCancel ? (
          <Button type="button" variant="outline" disabled={busy} onClick={onCancel}>
            Cancel
          </Button>
        ) : null}
      </div>
      {error ? <p className="text-sm text-destructive">{error}</p> : null}
    </form>
  );
}