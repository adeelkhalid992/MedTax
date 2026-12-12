import { useEffect, useState } from "react";
import { toast } from "sonner";
import { useMediaQuery } from "@/hooks/useMediaQuery";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import type { Patient } from "../api";
import { PatientRegisterFormFields } from "./PatientRegisterFormFields";

type PatientRegisterSheetProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  initialName?: string;
  onRegistered?: (patient: Patient) => void;
  onBillPatient?: (patient: Patient) => void;
  returnFocusRef?: React.RefObject<HTMLElement | null>;
};

export function PatientRegisterSheet({
  open,
  onOpenChange,
  initialName,
  onRegistered,
  onBillPatient,
  returnFocusRef,
}: PatientRegisterSheetProps) {
  const isDesktop = useMediaQuery("(min-width: 1024px)");
  const [successPatient, setSuccessPatient] = useState<Patient | null>(null);

  useEffect(() => {
    if (!open) {
      setSuccessPatient(null);
    }
  }, [open]);

  function handleClose(next: boolean) {
    if (!next) {
      onOpenChange(false);
      window.requestAnimationFrame(() => returnFocusRef?.current?.focus());
    } else {
      onOpenChange(true);
    }
  }

  function handleRegistered(patient: Patient) {
    setSuccessPatient(patient);
    toast.success("Patient registered", { description: patient.mrNumber });
    onRegistered?.(patient);
  }

  const body =
    successPatient === null ? (
      <PatientRegisterFormFields
        idPrefix="sheet-reg"
        initialName={initialName ?? ""}
        key={open ? `open-${initialName ?? ""}` : "closed"}
        onRegistered={handleRegistered}
        onCancel={() => handleClose(false)}
      />
    ) : (
      <div className="grid gap-4">
        <p className="text-sm text-muted-foreground">
          Registered <strong className="text-foreground">{successPatient.mrNumber}</strong> — {successPatient.name}
        </p>
        <div className="flex flex-wrap gap-2">
          {onBillPatient ? (
            <Button
              type="button"
              onClick={() => {
                onBillPatient(successPatient);
                handleClose(false);
              }}
            >
              Bill now
            </Button>
          ) : null}
          <Button type="button" variant="outline" onClick={() => handleClose(false)}>
            Done
          </Button>
        </div>
      </div>
    );

  if (isDesktop) {
    return (
      <Dialog open={open} onOpenChange={handleClose}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>Register patient</DialogTitle>
            <DialogDescription>Add a new patient for billing and tax submission.</DialogDescription>
          </DialogHeader>
          {body}
        </DialogContent>
      </Dialog>
    );
  }

  return (
    <Sheet open={open} onOpenChange={handleClose}>
      <SheetContent side="bottom" className="max-h-[90vh] overflow-y-auto">
        <SheetHeader>
          <SheetTitle>Register patient</SheetTitle>
          <SheetDescription>Add a new patient for billing and tax submission.</SheetDescription>
        </SheetHeader>
        <div className="px-4 pb-4">{body}</div>
      </SheetContent>
    </Sheet>
  );
}