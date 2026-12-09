// Share accessible table elements and styling across record lists.
import { cn } from "@/lib/utils";
import type { PropsWithChildren } from "react";

export function Table({ children }: PropsWithChildren) {
  return <table className="w-full border-separate border-spacing-0">{children}</table>;
}

export function Th({ children, className }: PropsWithChildren<{ className?: string }>) {
  return (
    <th
      className={cn(
        "border-b border-border bg-slate-50 px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-[0.12em] text-slate-500",
        className,
      )}
    >
      {children}
    </th>
  );
}

export function Td({ children, className }: PropsWithChildren<{ className?: string }>) {
  return <td className={cn("border-b border-border/80 px-4 py-3.5 text-sm text-slate-700", className)}>{children}</td>;
}
