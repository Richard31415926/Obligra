// Translate machine-readable statuses into compact presentation labels.
import { Badge } from "@/components/ui/badge";
import { cn, humanizeEnum } from "@/lib/utils";

const palette: Record<string, string> = {
  Active: "border-emerald-200 bg-emerald-50 text-emerald-700",
  InProgress: "border-sky-200 bg-sky-50 text-sky-700",
  AwaitingEvidence: "border-blue-200 bg-blue-50 text-blue-700",
  UnderReview: "border-indigo-200 bg-indigo-50 text-indigo-700",
  Satisfied: "border-emerald-200 bg-emerald-50 text-emerald-700",
  Overdue: "border-rose-200 bg-rose-50 text-rose-700",
  AtRisk: "border-amber-200 bg-amber-50 text-amber-700",
  Breached: "border-red-200 bg-red-50 text-red-700",
  Waived: "border-violet-200 bg-violet-50 text-violet-700",
  Closed: "border-slate-200 bg-slate-100 text-slate-700",
  Draft: "border-slate-200 bg-slate-100 text-slate-700",
  PendingApproval: "border-amber-200 bg-amber-50 text-amber-700",
  Pending: "border-amber-200 bg-amber-50 text-amber-700",
  Approved: "border-emerald-200 bg-emerald-50 text-emerald-700",
  Rejected: "border-rose-200 bg-rose-50 text-rose-700",
  Critical: "border-red-200 bg-red-50 text-red-700",
  High: "border-amber-200 bg-amber-50 text-amber-700",
  Medium: "border-blue-200 bg-blue-50 text-blue-700",
  Low: "border-emerald-200 bg-emerald-50 text-emerald-700",
  Escalated: "border-red-200 bg-red-50 text-red-700",
  Renewed: "border-emerald-200 bg-emerald-50 text-emerald-700",
  Planned: "border-sky-200 bg-sky-50 text-sky-700",
  NotStarted: "border-slate-200 bg-slate-100 text-slate-700",
  InNegotiation: "border-amber-200 bg-amber-50 text-amber-700",
  Terminated: "border-rose-200 bg-rose-50 text-rose-700",
  Extension: "border-sky-200 bg-sky-50 text-sky-700",
  TemporaryWaiver: "border-amber-200 bg-amber-50 text-amber-700",
  PermanentWaiver: "border-violet-200 bg-violet-50 text-violet-700",
  DueSoon: "border-blue-200 bg-blue-50 text-blue-700",
  EvidenceReviewRequest: "border-indigo-200 bg-indigo-50 text-indigo-700",
  EvidenceRejected: "border-rose-200 bg-rose-50 text-rose-700",
  RenewalNotice: "border-amber-200 bg-amber-50 text-amber-700",
  RiskEscalation: "border-red-200 bg-red-50 text-red-700",
  ExceptionDecision: "border-violet-200 bg-violet-50 text-violet-700",
  Assignment: "border-sky-200 bg-sky-50 text-sky-700",
};

export function StatusPill({ value }: { value: string }) {
  return <Badge className={cn(palette[value] ?? "border-slate-200 bg-slate-100 text-slate-700")}>{humanizeEnum(value)}</Badge>;
}
