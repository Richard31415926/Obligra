"use client";
// Expose notice deadlines and renewal work in the operations workspace.

import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { EmptyState } from "@/components/workspace/empty-state";
import { StatusPill } from "@/components/workspace/status-pill";
import { formatDate } from "@/lib/utils";
import { useAuth } from "@/lib/auth-context";
import { api } from "@/lib/api";

export default function OperationsRenewalsPage() {
  const { state } = useAuth();

  const [statusFilter, setStatusFilter] = useState("");
  const [page, setPage] = useState(1);

  const renewalsQuery = useQuery({
    queryKey: ["operations-renewals", page, statusFilter, state?.user.id],
    queryFn: () => {
      const params = new URLSearchParams();
      params.set("page", String(page));
      params.set("pageSize", "12");
      params.set("sortDirection", "asc");
      if (statusFilter) {
        params.set("negotiationStatus", statusFilter);
      }
      if (state?.user.id) {
        params.set("renewalOwnerUserId", state.user.id);
      }
      return api.renewals(state?.token ?? "", params);
    },
    enabled: Boolean(state?.token),
  });

  return (
    <div className="space-y-5">
      <div>
        <p className="headline-kicker">Operations</p>
        <h1 className="display-title text-4xl leading-none text-slate-900">Renewal Worklist</h1>
        <p className="mt-1 text-sm text-slate-600">Contracts in your renewal portfolio, sorted by notice deadline risk.</p>
      </div>

      <Card>
        <CardHeader>
          <div className="flex flex-wrap items-center justify-between gap-3">
            <CardTitle>Renewal Windows</CardTitle>
            <select
              className="rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900"
              value={statusFilter}
              onChange={(event) => {
                setPage(1);
                setStatusFilter(event.target.value);
              }}
            >
              <option value="">All negotiation states</option>
              <option value="NotStarted">Not Started</option>
              <option value="Planned">Planned</option>
              <option value="InNegotiation">In Negotiation</option>
              <option value="Escalated">Escalated</option>
              <option value="Renewed">Renewed</option>
              <option value="Terminated">Terminated</option>
            </select>
          </div>
        </CardHeader>
        <CardContent>
          {renewalsQuery.isLoading ? <p className="text-sm text-muted-foreground">Loading renewals...</p> : null}
          {renewalsQuery.isError ? <p className="text-sm text-rose-600">Failed to load renewals.</p> : null}

          {renewalsQuery.data?.items.length ? (
            <div className="space-y-2">
              {renewalsQuery.data.items.map((renewal) => (
                <div key={renewal.id} className="rounded-lg border border-border/60 bg-slate-50 p-3">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <div>
                      <p className="text-sm font-medium text-slate-900">{renewal.contractTitle}</p>
                      <p className="text-xs text-muted-foreground">{renewal.counterpartyName}</p>
                    </div>
                    <StatusPill value={renewal.negotiationStatus} />
                  </div>

                  <div className="mt-2 grid gap-2 text-xs text-slate-600 md:grid-cols-3">
                    <p>Notice deadline: {formatDate(renewal.noticeDeadline)}</p>
                    <p>Renewal window: {formatDate(renewal.renewalWindowStart)} to {formatDate(renewal.renewalWindowEnd)}</p>
                    <p className={renewal.daysUntilNotice <= 21 ? "text-rose-600" : "text-slate-600"}>Days to notice: {renewal.daysUntilNotice}</p>
                  </div>

                  <p className="mt-2 text-xs text-muted-foreground">Risk notes: {renewal.riskNotes || "No risk note provided."}</p>
                </div>
              ))}
            </div>
          ) : (
            !renewalsQuery.isLoading && <EmptyState title="No renewals assigned" description="When you own renewal records they will appear here." />
          )}

          {renewalsQuery.data ? (
            <div className="mt-4 flex items-center justify-between text-sm text-slate-600">
              <p>
                Page {renewalsQuery.data.page} of {renewalsQuery.data.totalPages}
              </p>
              <div className="space-x-2">
                <Button variant="secondary" disabled={page <= 1} onClick={() => setPage((current) => current - 1)}>
                  Previous
                </Button>
                <Button
                  variant="secondary"
                  disabled={page >= renewalsQuery.data.totalPages}
                  onClick={() => setPage((current) => current + 1)}
                >
                  Next
                </Button>
              </div>
            </div>
          ) : null}
        </CardContent>
      </Card>
    </div>
  );
}
