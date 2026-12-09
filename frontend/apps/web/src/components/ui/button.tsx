// Share action variants and styling across forms and operational controls.
import * as React from "react";
import { cn } from "@/lib/utils";

type ButtonProps = React.ButtonHTMLAttributes<HTMLButtonElement> & {
  variant?: "default" | "secondary" | "ghost" | "destructive";
};

export function Button({ className, variant = "default", ...props }: ButtonProps) {
  return (
    <button
      className={cn(
        "inline-flex items-center justify-center gap-2 rounded-lg border px-4 py-2.5 text-sm font-medium transition duration-150",
        "disabled:pointer-events-none disabled:opacity-50",
        "focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/20 focus-visible:ring-offset-2 focus-visible:ring-offset-background",
        variant === "default" &&
          "border-primary bg-primary text-primary-foreground shadow-elevated hover:bg-blue-700 focus-visible:ring-primary",
        variant === "secondary" &&
          "border-border bg-white text-slate-700 hover:border-slate-300 hover:bg-slate-50 focus-visible:ring-slate-300",
        variant === "ghost" &&
          "border-transparent bg-transparent text-slate-600 hover:border-border hover:bg-slate-100 hover:text-slate-900 focus-visible:ring-slate-300",
        variant === "destructive" &&
          "border-destructive bg-destructive text-destructive-foreground hover:bg-red-700 focus-visible:ring-destructive",
        className,
      )}
      {...props}
    />
  );
}
