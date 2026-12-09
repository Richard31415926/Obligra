// Offer a reusable style for compact labels and state indicators.
import { cn } from "@/lib/utils";
import type { PropsWithChildren } from "react";

export function Badge({ children, className }: PropsWithChildren<{ className?: string }>) {
  return (
    <span
      className={cn(
        "inline-flex items-center rounded-full border border-border bg-slate-50 px-2.5 py-1 text-[11px] font-semibold tracking-[0.01em] text-slate-600",
        className,
      )}
    >
      {children}
    </span>
  );
}
