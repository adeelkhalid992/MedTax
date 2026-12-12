import { Card } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";

export function BillingFormSkeleton() {
  return (
    <div className="space-y-6">
      <Card className="space-y-4 p-4">
        <Skeleton className="h-5 w-24" />
        <Skeleton className="h-9 w-full max-w-md" />
      </Card>
      <Card className="space-y-4 p-4">
        <Skeleton className="h-5 w-20" />
        {Array.from({ length: 3 }).map((_, i) => (
          <div key={i} className="flex items-end gap-3">
            <Skeleton className="h-9 flex-1" />
            <Skeleton className="h-9 w-20" />
            <Skeleton className="h-9 w-24" />
            <Skeleton className="h-9 w-9" />
          </div>
        ))}
        <Skeleton className="h-9 w-28" />
      </Card>
      <Card className="p-4">
        <div className="flex items-end justify-between">
          <div className="space-y-2">
            <Skeleton className="h-4 w-32" />
            <Skeleton className="h-6 w-24" />
          </div>
          <Skeleton className="h-10 w-32" />
        </div>
      </Card>
    </div>
  );
}