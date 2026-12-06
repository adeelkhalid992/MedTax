import { useState } from "react";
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
  const [lastRegistered, setLastRegistered] = useState<Patient | null>(null);

  async function onSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (cnic && !isValidCnic(cnic)) {
      setMessage("Invalid CNIC");
      return;
    }
    const p = await registerPatient({
      name,
      cnic: cnic || undefined,
      province,
      district,
    });
    setMessage(`Registered ${p.mrNumber}`);
    setLastRegistered(p);
    onRegistered?.();
  }

  return (
    <form onSubmit={onSubmit} style={{ display: "grid", gap: 8, maxWidth: 400 }}>
      <h2>Patient registration</h2>
      <input placeholder="Name*" value={name} onChange={(e) => setName(e.target.value)} required />
      <input
        placeholder={`CNIC (${FORM_HINTS.cnic})`}
        value={cnic}
        onChange={(e) => setCnic(formatCnicInput(e.target.value))}
      />
      <input placeholder="Province*" value={province} onChange={(e) => setProvince(e.target.value)} required />
      <input placeholder="District*" value={district} onChange={(e) => setDistrict(e.target.value)} required />
      <button type="submit">Register</button>
      {message && (
        <p style={{ margin: 0 }}>
          {message}
          {lastRegistered && onBillPatient && (
            <>
              {" "}
              <button type="button" onClick={() => onBillPatient(lastRegistered)}>
                Bill now
              </button>
            </>
          )}
        </p>
      )}
    </form>
  );
}