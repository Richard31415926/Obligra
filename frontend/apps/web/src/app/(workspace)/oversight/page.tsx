"use client";

import { useMemo } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Legend,
  Line,
  LineChart,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import { AlertTriangle, BadgeDollarSign, CalendarRange, RefreshCcw } from "lucide-react";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { MetricCard } from "@/components/workspace/metric-card";
import { StatusPill } from "@/components/workspace/status-pill";
import { Button } from "@/components/ui/button";
import { EmptyState } from "@/components/workspace/empty-state";
import { AuthGuard } from "@/components/workspace/auth-guard";
import { formatCurrency, formatDate, humanizeEnum } from "@/lib/utils";
import { useAuth } from "@/lib/auth-context";
import { api } from "@/lib/api";

const PIE_COLORS = ["#2563eb", "#0f766e", "#7c3aed", "#d97706", "#dc2626", "#475569"];
const chartGrid = "#e2e8f0";
const chartAxis = "#64748b";
const queueCardClass = "rounded-xl border border-border bg-slate-50 p-4";

// Present server-computed risk metrics for management rather than recomputing them in charts.
export default function OversightDashboardPage() {
  const { state } = useAuth();

  const dashboardQuery = useQuery({
    queryKey: ["management-dashboard"],
    queryFn: () => api.managementDashboard(state?.token ?? ""),
    enabled: Boolean(state?.token),
  });

  const riskRefreshMutation = useMutation({
    mutationFn: () => api.refreshRisk(state?.token ?? ""),
  });

  const renewalsQuery = useQuery({
    queryKey: ["renewals", "dashboard-list"],
    queryFn: () => {
      const params = new URLSearchParams();
      params.set("page", "1");
      params.set("pageSize", "8");
      params.set("sortDirection", "asc");
      return api.renewals(state?.token ?? "", params);
    },
    enabled: Boolean(state?.token),
  });

  const evidenceQueueQuery = useQuery({
    queryKey: ["evidence-queue"],
    queryFn: () => api.evidenceQueue(state?.token ?? ""),
    enabled: Boolean(state?.token),
  });

  const dueSoonObligationsQuery = useQuery({
    queryKey: ["dashboard-due-soon-obligations"],
    queryFn: () => {
      const params = new URLSearchParams();
      params.set("page", "1");
      params.set("pageSize", "8");
      const today = new Date();
      const in21 = new Date(today.getTime() + 21 * 24 * 60 * 60 * 1000);
      params.set("dueAfter", today.toISOString().slice(0, 10));
      params.set("dueBefore", in21.toISOString().slice(0, 10));
      return api.obligations(state?.token ?? "", params);
    },
    enabled: Boolean(state?.token),
  });

  const exposureRows = useMemo(() => dashboardQuery.data?.counterpartyExposure.slice(0, 6) ?? [], [dashboardQuery.data]);

  if (dashboardQuery.isLoading) {
    return <p className="px-2 py-8 text-sm text-muted-foreground">Loading management dashboard...</p>;
  }

  if (dashboardQuery.isError || !dashboardQuery.data) {
    return <p className="px-2 py-8 text-sm text-rose-600">Management dashboard could not be loaded.</p>;
  }

  const dashboard = dashboardQuery.data;

  return (
    <AuthGuard requiredPermission="dashboard.read">
      <div className="space-y-4">
        <section className="workspace-hero top-rule overflow-hidden">
          <div className="flex flex-wrap items-start justify-between gap-4 border-b border-border pb-5">
            <div>
              <p className="headline-kicker">Management Console</p>
              <h1 className="display-title mt-2 text-[2rem] text-slate-900">Portfolio Risk Dashboard</h1>
              <p className="mt-3 max-w-3xl text-sm leading-7 text-slate-600">
                Executive view of overdue exposure, evidence backlog, renewal pressure, counterparty concentration, and
                service credit signals across the active contract portfolio.
              </p>
            </div>
            <div className="flex flex-wrap items-center gap-2">
              <StatusPill value="AtRisk" />
              <StatusPill value="RenewalNotice" />
              <StatusPill value="EvidenceReviewRequest" />
              <Button variant="secondary" onClick={() => riskRefreshMutation.mutate()} disabled={riskRefreshMutation.isPending}>
                <RefreshCcw className="h-4 w-4" />
                {riskRefreshMutation.isPending ? "Refreshing..." : "Refresh Risk Signals"}
              </Button>
            </div>
          </div>

          <div className="mt-5 grid gap-4 xl:grid-cols-[1.12fr_0.88fr]">
            <div className="grid gap-4 md:grid-cols-3">
              <div className="rounded-xl border border-border bg-white px-4 py-4">
                <div className="flex items-start justify-between gap-3">
                  <div>
                    <p className="section-label">Immediate pressure</p>
                    <p className="mt-3 text-3xl font-semibold tracking-[-0.03em] text-rose-600">{dashboard.overdueCount}</p>
                    <p className="mt-2 text-sm text-slate-500">Overdue obligations currently unresolved.</p>
                  </div>
                  <div className="rounded-lg bg-rose-50 p-2 text-rose-700">
                    <AlertTriangle className="h-4 w-4" />
                  </div>
                </div>
              </div>

              <div className="rounded-xl border border-border bg-white px-4 py-4">
                <div className="flex items-start justify-between gap-3">
                  <div>
                    <p className="section-label">Renewal window</p>
                    <p className="mt-3 text-3xl font-semibold tracking-[-0.03em] text-slate-900">{renewalsQuery.data?.items.length ?? 0}</p>
                    <p className="mt-2 text-sm text-slate-500">Contracts inside active notice or review windows.</p>
                  </div>
                  <div className="rounded-lg bg-amber-50 p-2 text-amber-700">
                    <CalendarRange className="h-4 w-4" />
                  </div>
                </div>
              </div>

              <div className="rounded-xl border border-border bg-white px-4 py-4">
                <div className="flex items-start justify-between gap-3">
                  <div>
                    <p className="section-label">Credit exposure</p>
                    <p className="mt-3 text-3xl font-semibold tracking-[-0.03em] text-slate-900">
                      {formatCurrency(exposureRows.reduce((sum, row) => sum + row.serviceCreditExposure, 0))}
                    </p>
                    <p className="mt-2 text-sm text-slate-500">Visible service credit concentration in current sample.</p>
                  </div>
                  <div className="rounded-lg bg-blue-50 p-2 text-blue-700">
                    <BadgeDollarSign className="h-4 w-4" />
                  </div>
                </div>
              </div>
            </div>

            <div className="rounded-xl border border-border bg-slate-50 px-4 py-4">
              <p className="section-label">Risk posture summary</p>
              <div className="mt-3 grid gap-3 md:grid-cols-3 xl:grid-cols-1">
                <div className="rounded-lg border border-slate-200 bg-white px-3 py-3 text-sm leading-6 text-slate-600">
                  Upcoming due and overdue volumes are surfaced from server-side obligation queries.
                </div>
                <div className="rounded-lg border border-slate-200 bg-white px-3 py-3 text-sm leading-6 text-slate-600">
                  Evidence review backlog and exception decisions feed directly into workflow status and history.
                </div>
                <div className="rounded-lg border border-slate-200 bg-white px-3 py-3 text-sm leading-6 text-slate-600">
                  Renewal notice pressure remains visible alongside service credit exposure and counterparty concentration.
                </div>
              </div>
            </div>
          </div>
        </section>

        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-5">
          <MetricCard label="Upcoming Due" value={dashboard.upcomingDueCount} />
          <MetricCard label="Overdue Obligations" value={dashboard.overdueCount} tone="alert" />
          <MetricCard label="At Risk / Breach" value={dashboard.atRiskCount} tone="alert" />
          <MetricCard label="Evidence Backlog" value={dashboard.evidenceBacklogCount} />
          <MetricCard label="Satisfaction Rate" value={`${dashboard.satisfactionRate}%`} tone="good" />
        </div>

        <div className="grid gap-4 xl:grid-cols-2">
          <Card>
            <CardHeader>
              <CardTitle>Obligations by Category</CardTitle>
            </CardHeader>
            <CardContent className="h-80">
              <ResponsiveContainer width="100%" height="100%">
                <PieChart>
                  <Pie
                    data={dashboard.obligationsByCategory}
                    dataKey="count"
                    nameKey="category"
                    outerRadius={108}
                    innerRadius={54}
                    isAnimationActive={false}
                    paddingAngle={2}
                    labelLine={false}
                    label={(item) => humanizeEnum(String(item.name))}
                  >
                    {dashboard.obligationsByCategory.map((entry, index) => (
                      <Cell key={entry.category} fill={PIE_COLORS[index % PIE_COLORS.length]} />
                    ))}
                  </Pie>
                  <Tooltip />
                </PieChart>
              </ResponsiveContainer>
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Service Credit / Breach Trend</CardTitle>
            </CardHeader>
            <CardContent className="h-80">
              <ResponsiveContainer width="100%" height="100%">
                <LineChart data={dashboard.serviceCreditTrend}>
                  <CartesianGrid strokeDasharray="3 3" stroke={chartGrid} />
                  <XAxis dataKey="label" stroke={chartAxis} />
                  <YAxis stroke={chartAxis} />
                  <Tooltip />
                  <Legend />
                  <Line type="monotone" dataKey="value" name="Service credits" stroke="#2563eb" strokeWidth={2.5} isAnimationActive={false} />
                </LineChart>
              </ResponsiveContainer>
            </CardContent>
          </Card>
        </div>

        <div className="grid gap-4 xl:grid-cols-2">
          <Card>
            <CardHeader>
              <CardTitle>Open Work by Owner</CardTitle>
            </CardHeader>
            <CardContent className="h-80">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={dashboard.obligationsByOwner} layout="vertical" margin={{ left: 36 }}>
                  <CartesianGrid strokeDasharray="3 3" stroke={chartGrid} />
                  <XAxis type="number" stroke={chartAxis} />
                  <YAxis type="category" dataKey="ownerName" width={124} stroke={chartAxis} />
                  <Tooltip />
                  <Bar dataKey="openCount" fill="#0f766e" radius={[0, 4, 4, 0]} isAnimationActive={false} />
                </BarChart>
              </ResponsiveContainer>
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>At-Risk Counterparties</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3">
              {exposureRows.length ? (
                exposureRows.map((row) => (
                  <div key={row.counterpartyName} className={queueCardClass}>
                    <div className="flex items-center justify-between gap-2">
                      <p className="text-sm font-medium text-slate-900">{row.counterpartyName}</p>
                      <p className="text-sm font-semibold text-amber-700">{formatCurrency(row.serviceCreditExposure)}</p>
                    </div>
                    <p className="mt-2 text-xs text-slate-500">
                      {row.atRiskObligations} obligations currently in at-risk or overdue status
                    </p>
                  </div>
                ))
              ) : (
                <EmptyState title="No concentration risk" description="No counterparty concentration is currently flagged." />
              )}
            </CardContent>
          </Card>
        </div>

        <div className="grid gap-4 xl:grid-cols-3">
          <Card>
            <CardHeader>
              <CardTitle>Approaching Deadlines</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3">
              {dueSoonObligationsQuery.data?.items.length ? (
                dueSoonObligationsQuery.data.items.map((item) => (
                  <div key={item.id} className={queueCardClass}>
                    <p className="text-sm font-medium text-slate-900">{item.title}</p>
                    <p className="mt-1 text-xs text-slate-500">{item.contractTitle} · {item.ownerName}</p>
                    <div className="mt-3 flex items-center justify-between gap-2">
                      <StatusPill value={item.status} />
                      <p className="text-xs text-slate-500">Due {formatDate(item.dueDate)}</p>
                    </div>
                  </div>
                ))
              ) : (
                <EmptyState title="No due-soon obligations" description="No obligations are due in the next 21 days." />
              )}
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Evidence Review Backlog</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3">
              {evidenceQueueQuery.data?.length ? (
                evidenceQueueQuery.data.slice(0, 8).map((item) => (
                  <div key={item.id} className={queueCardClass}>
                    <div className="flex items-center justify-between gap-2">
                      <p className="text-sm font-medium text-slate-900">{item.obligationTitle}</p>
                      <StatusPill value={item.reviewStatus} />
                    </div>
                    <p className="mt-2 text-xs text-slate-500">{item.fileName} · by {item.submittedBy}</p>
                  </div>
                ))
              ) : (
                <EmptyState title="No backlog" description="No pending evidence submissions currently require review." />
              )}
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Notice Window Pressure</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3">
              {renewalsQuery.data?.items.length ? (
                renewalsQuery.data.items.map((item) => (
                  <div key={item.id} className={queueCardClass}>
                    <div className="flex items-center justify-between gap-2">
                      <p className="text-sm font-medium text-slate-900">{item.contractTitle}</p>
                      <StatusPill value={item.negotiationStatus} />
                    </div>
                    <p className="mt-1 text-xs text-slate-500">{item.counterpartyName}</p>
                    <p className={item.daysUntilNotice <= 21 ? "mt-2 text-xs text-rose-600" : "mt-2 text-xs text-slate-500"}>
                      Notice deadline: {formatDate(item.noticeDeadline)} ({item.daysUntilNotice} days)
                    </p>
                  </div>
                ))
              ) : (
                <EmptyState title="No notice pressure" description="No contracts are currently inside the monitored notice window." />
              )}
            </CardContent>
          </Card>
        </div>
      </div>
    </AuthGuard>
  );
}
