// Provide consistent multiline input for notes and decision rationale.
import { cn } from "@/lib/utils";
import type { TextareaHTMLAttributes } from "react";

export function Textarea(props: TextareaHTMLAttributes<HTMLTextAreaElement>) {
  return (
    <textarea
      {...props}
      className={cn(
        "min-h-24 w-full rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900",
        "placeholder:text-slate-400 focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/15",
        props.className,
      )}
    />
  );
}
