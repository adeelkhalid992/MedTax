import type { RefObject } from "react";
import { PatientSearchCombobox } from "@/features/patients/components/PatientSearchCombobox";
import type { Patient } from "@/features/patients/api";
import { BillingStepCard } from "./BillingStepCard";

type BillingPatientStepProps = {
  selected: Patient | null;
  onSelect: (patient: Patient | null) => void;
  patientInputRef: RefObject<HTMLInputElement | null>;
  onRequestRegisterDialog: (prefillName: string) => void;
};

export function BillingPatientStep({
  selected,
  onSelect,
  patientInputRef,
  onRequestRegisterDialog,
}: BillingPatientStepProps) {
  return (
    <BillingStepCard
      step={1}
      title="Patient"
      description="Search by name or MR number. If no one matches, register the patient first."
    >
      <PatientSearchCombobox
        label="Find patient"
        selected={selected}
        onSelect={onSelect}
        inputRef={patientInputRef}
        enableInlineRegister
        onRequestRegisterDialog={onRequestRegisterDialog}
      />
    </BillingStepCard>
  );
}