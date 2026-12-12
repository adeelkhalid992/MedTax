import * as React from "react"
import { toUiLabel } from "@/lib/text/uiLabelCase"
import { cn } from "@/lib/utils"

function formatLabelChildren(children: React.ReactNode): React.ReactNode {
  return React.Children.map(children, (child) => (typeof child === "string" ? toUiLabel(child) : child))
}

function Label({ className, children, ...props }: React.ComponentProps<"label">) {
  return (
    <label
      data-slot="label"
      className={cn(
        "flex items-center gap-2 text-sm leading-none font-medium select-none group-data-[disabled=true]:pointer-events-none group-data-[disabled=true]:opacity-50 peer-disabled:cursor-not-allowed peer-disabled:opacity-50",
        className
      )}
      {...props}
    >
      {formatLabelChildren(children)}
    </label>
  )
}

export { Label }
