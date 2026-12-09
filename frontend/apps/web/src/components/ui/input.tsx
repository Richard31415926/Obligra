// Keep text inputs consistent across filters and forms.
import { cn } from "@/lib/utils";
import type { InputHTMLAttributes } from "react";

export function Input(props: InputHTMLAttributes<HTMLInputElement>) {
  return (
    <input
      {...props}
      className={cn(
        "w-full rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900",
        "placeholder:text-slate-400 focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/15",
        props.className,
      )}
    />
  );
}
