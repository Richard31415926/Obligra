// Display summary metrics consistently across workboards.
import { Card, CardContent } from "@/components/ui/card";

export function MetricCard({
  label,
  value,
  tone,
}: {
  label: string;
  value: string | number;
  tone?: "neutral" | "alert" | "good";
}) {
  const toneClass =
    tone === "alert"
      ? "text-rose-600"
      : tone === "good"
        ? "text-emerald-600"
        : "text-slate-900";

  return (
    <Card className="top-rule overflow-hidden">
      <CardContent className="space-y-3 py-5">
        <p className="section-label">{label}</p>
        <p className={`text-3xl font-semibold tracking-[-0.03em] ${toneClass}`}>{value}</p>
      </CardContent>
    </Card>
  );
}
