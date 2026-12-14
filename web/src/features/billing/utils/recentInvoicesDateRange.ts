import { addDaysIso, todayInPakistan } from "@/lib/businessCalendar";

export function recentInvoicesSevenDayRange(): { from: string; to: string } {
  const to = todayInPakistan();
  const from = addDaysIso(to, -7);
  return { from, to };
}