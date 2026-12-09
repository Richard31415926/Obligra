"use client";

import { useQuery } from "@tanstack/react-query";
import Link from "next/link";
import { ArrowRight, CalendarClock, FileCheck2, Gavel } from "lucide-react";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { MetricCard } from "@/components/workspace/metric-card";
import { StatusPill } from "@/components/workspace/status-pill";
import { formatDate } from "@/lib/utils";
import { api } from "@/lib/api";
import { useAuth } from "@/lib/auth-context";

const laneSignals = [
  {
    label: "Due soon",
    key: "myDueSoonCount",
    icon: CalendarClock,
    iconClass: "text-blue-700",
    background: "bg-blue-50",
  },
  {
    label: "Pending reviews",
    key: "pendingEvidenceReviews",
    icon: FileCheck2,
    iconClass: "text-indigo-700",
    background: "bg-indigo-50",
  },
  {
    label: "Open exceptions",
    key: "openExceptionRequests",
    icon: Gavel,
    iconClass: "text-amber-700",
    background: "bg-amber-50",
  },
] as const;

const queueCardClass = "rounded-xl border border-border bg-slate-50 p-4";

// Focus the execution workspace on actionable due work rather than on portfolio aggregates.
export default function OperationsHomePage() {
  const { state } = useAuth();

  const dashboardQuery = useQuery({
    queryKey: ["operations-dashboard"],
    queryFn: () => api.operationsDashboard(state?.token ?? ""),
    enabled: Boolean(state?.token),
  });

  if (dashboardQuery.isLoading) {
    return <p className="px-2 py-8 text-sm text-muted-foreground">Loading operations workspace...</p>;
  }

  if (dashboardQuery.isError || !dashboardQuery.data) {
    return <p className="px-2 py-8 text-sm text-rose-600">Failed to load operations workspace.</p>;
  }

  const dashboard = dashboardQuery.data;

  return (
    <div className="space-y-4">
      <section className="workspace-hero top-rule overflow-hidden">
        <div className="flex flex-wrap items-start justify-between gap-4 border-b border-border pb-5">
          <div>
            <p className="headline-kicker">Operations Surface</p>
            <h1 className="display-title mt-2 text-[2rem] text-slate-900">Execution Workboard</h1>
            <p className="mt-3 max-w-3xl text-sm leading-7 text-slate-600">
              Daily operating view for obligation owners and contract operators managing due work, evidence handoff,
              recurring cycles, and active exception requests.
            </p>
          </div>
          <div className="rounded-xl border border-slate-200 bg-slate-50 px-4 py-3 text-sm text-slate-700">
            <p className="section-label">Queue posture</p>
            <div className="mt-2 flex flex-wrap gap-2">
              <StatusPill value="DueSoon" />
              <StatusPill value="AwaitingEvidence" />
              <StatusPill value="Extension" />
            </div>
          </div>
        </div>

        <div className="mt-5 grid gap-4 xl:grid-cols-[1.15fr_0.85fr]">
          <div className="grid gap-4 md:grid-cols-3">
            {laneSignals.map((signal) => {
              const Icon = signal.icon;
              const value = dashboard[signal.key];
              return (
                <div key={signal.label} className="rounded-xl border border-border bg-white px-4 py-4">
                  <div className="flex items-start justify-between gap-3">
                    <div>
                      <p className="section-label">{signal.label}</p>
                      <p className="mt-3 text-3xl font-semibold tracking-[-0.03em] text-slate-900">{value}</p>
                    </div>
                    <div className={`rounded-lg p-2 ${signal.background} ${signal.iconClass}`}>
                      <Icon className="h-4 w-4" />
                    </div>
                  </div>
                </div>
              );
            })}
          </div>

          <div className="rounded-xl border border-border bg-slate-50 px-4 py-4">
            <p className="section-label">Execution guidance</p>
            <div className="mt-3 grid gap-3 md:grid-cols-3 xl:grid-cols-1">
              <div className="rounded-lg border border-slate-200 bg-white px-3 py-3 text-sm leading-6 text-slate-600">
                Prioritize obligations inside the next 14-day due horizon.
              </div>
              <div className="rounded-lg border border-slate-200 bg-white px-3 py-3 text-sm leading-6 text-slate-600">
                Evidence-required items cannot close without reviewer approval.
              </div>
              <div className="rounded-lg border border-slate-200 bg-white px-3 py-3 text-sm leading-6 text-slate-600">
                Approved exceptions change effective due logic and remain visible in timeline history.
              </div>
            </div>
          </div>
        </div>
      </section>

      <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-4">
        <MetricCard label="Due Soon" value={dashboard.myDueSoonCount} />
        <MetricCard label="Overdue" value={dashboard.myOverdueCount} tone="alert" />
        <MetricCard label="Evidence Reviews" value={dashboard.pendingEvidenceReviews} />
        <MetricCard label="Open Exceptions" value={dashboard.openExceptionRequests} />
      </div>

      <div className="grid gap-4 xl:grid-cols-[1.1fr_0.9fr]">
        <Card>
          <CardHeader>
            <div className="flex items-center justify-between gap-3">
              <CardTitle>Next Assigned Work</CardTitle>
              <p className="section-label">Owner queue</p>
            </div>
          </CardHeader>
          <CardContent>
            <div className="space-y-3">
              {dashboard.nextItems.map((item) => (
                <div key={item.obligationId} className={queueCardClass}>
                  <div className="flex flex-wrap items-start justify-between gap-3">
                    <div>
                      <Link
                        href={`/operations/obligations/${item.obligationId}`}
                        className="inline-flex items-center gap-2 text-sm font-medium text-slate-900 underline-offset-4 hover:text-blue-700 hover:underline"
                      >
                        {item.title}
                        <ArrowRight className="h-3.5 w-3.5" />
                      </Link>
                      <p className="mt-1 text-xs text-slate-500">{item.contractTitle}</p>
                    </div>
                    <StatusPill value={item.status} />
                  </div>
                  <div className="mt-3 flex items-center justify-between gap-3 text-xs text-slate-500">
                    <span>Due {formatDate(item.dueDate)}</span>
                    <span>Execution item</span>
                  </div>
                </div>
              ))}
            </div>
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <div className="flex items-center justify-between gap-3">
              <CardTitle>Workflow Controls</CardTitle>
              <p className="section-label">Server enforced</p>
            </div>
          </CardHeader>
          <CardContent className="space-y-3">
            <div className={queueCardClass}>
              <p className="text-sm font-medium text-slate-900">Evidence-driven completion</p>
              <p className="mt-2 text-sm leading-6 text-slate-600">Completion remains blocked until evidence review is approved when the obligation requires evidence.</p>
            </div>
            <div className={queueCardClass}>
              <p className="text-sm font-medium text-slate-900">Recurring obligation cycles</p>
              <p className="mt-2 text-sm leading-6 text-slate-600">Monthly, quarterly, and annual cycles are tracked independently without closing the parent obligation permanently.</p>
            </div>
            <div className={queueCardClass}>
              <p className="text-sm font-medium text-slate-900">Exception workflow</p>
              <p className="mt-2 text-sm leading-6 text-slate-600">Extensions and waivers require review, preserve rationale, and affect effective due-date logic only after approval.</p>
            </div>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
