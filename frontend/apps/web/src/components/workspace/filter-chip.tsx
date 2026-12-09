// Represent an active filter visibly without embedding query logic in the control.
import { X } from "lucide-react";
import { Button } from "@/components/ui/button";

export function FilterChip({
  label,
  value,
  onClear,
}: {
  label: string;
  value: string;
  onClear: () => void;
}) {
  return (
    <span className="inline-flex items-center gap-2 rounded-full border border-blue-200 bg-blue-50 px-3 py-1 text-[11px] font-medium text-blue-700">
      <span>{label}: {value}</span>
      <Button type="button" variant="ghost" className="h-5 w-5 rounded-full p-0 text-blue-700 hover:bg-blue-100" onClick={onClear}>
        <X className="h-3 w-3" />
      </Button>
    </span>
  );
}
