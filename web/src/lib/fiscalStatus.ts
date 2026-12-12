import type { badgeVariants } from "@/components/ui/badge";
import type { VariantProps } from "class-variance-authority";

export type BadgeVariant = NonNullable<VariantProps<typeof badgeVariants>["variant"]>;

const FBR_STATUS_VARIANT: Record<number, BadgeVariant> = {
  0: "secondary",
  1: "warning",
  2: "success",
  3: "destructive",
};

export function fbrStatusVariant(status: number): BadgeVariant {
  return FBR_STATUS_VARIANT[status] ?? "secondary";
}

export function praLedgerBadgeVariant(
  pending: boolean | null,
  failed: boolean | null,
  applicable: boolean,
): BadgeVariant {
  if (!applicable) return "secondary";
  if (failed === true) return "destructive";
  if (failed === false) return "success";
  if (pending || failed === null) return "warning";
  return "secondary";
}