// Explain why a view has no records and where to continue.
import { FileSearch2 } from "lucide-react";

export function EmptyState({ title, description }: { title: string; description: string }) {
  return (
    <div className="rounded-xl border border-dashed border-border bg-slate-50 px-6 py-12 text-center">
      <div className="mx-auto flex h-11 w-11 items-center justify-center rounded-full border border-border bg-white">
        <FileSearch2 className="h-5 w-5 text-slate-400" />
      </div>
      <p className="mt-4 text-sm font-medium text-slate-900">{title}</p>
      <p className="mt-2 text-sm leading-6 text-slate-500">{description}</p>
    </div>
  );
}
