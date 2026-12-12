import { useEffect } from "react";

function isEditableTarget(target: EventTarget | null): boolean {
  if (!(target instanceof HTMLElement)) return false;
  const tag = target.tagName;
  return tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT" || target.isContentEditable;
}

type KeyboardShortcutHandlers = {
  onNewInvoice?: () => void;
  onPrintReceipt?: () => void;
};

export function useKeyboardShortcuts({ onNewInvoice, onPrintReceipt }: KeyboardShortcutHandlers) {
  useEffect(() => {
    function onKeyDown(e: KeyboardEvent) {
      if (isEditableTarget(e.target)) return;

      const mod = e.ctrlKey || e.metaKey;
      if (mod && e.key.toLowerCase() === "n") {
        e.preventDefault();
        onNewInvoice?.();
        return;
      }
      if (mod && e.key.toLowerCase() === "p") {
        if (onPrintReceipt) {
          e.preventDefault();
          onPrintReceipt();
        }
      }
    }

    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [onNewInvoice, onPrintReceipt]);
}