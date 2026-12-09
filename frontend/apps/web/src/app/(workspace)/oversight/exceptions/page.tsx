"use client";
// Let managers triage extension and waiver requests in one decision queue.

import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { CalendarRange, ClockArrowUp, ShieldCheck } from "lucide-react";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { AuthGuard } from "@/components/workspace/auth-guard";
import { EmptyState } from "@/components/workspace/empty-state";
import { StatusPill } from "@/components/workspace/status-pill";
import { formatDate } from "@/lib/utils";
import { useAuth } from "@/lib/auth-context";
import { api } from "@/lib/api";

const EXCEPTION_TYPES = ["", "Extension", "TemporaryWaiver", "PermanentWaiver"] as const;
const EXCEPTION_STATUSES = ["", "Pending", "Approved", "Rejected", "Expired", "Revoked"] as const;
const blockClass = "rounded-xl border border-border bg-slate-50 p-4";
const selectClass = "w-full rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900 focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/15";

export default function OversightExceptionsPage() {
  const { state } = useAuth();
  const queryClient = useQueryClient();

  const [page, setPage] = useState(1);
  const [statusFilter, setStatusFilter] = useState("");
  const [typeFilter, setTypeFilter] = useState("");
  const [selectedId, setSelectedId] = useState<string | null>(null);

  const [decision, setDecision] = useState<"Approved" | "Rejected">("Approved");
  const [decisionNotes, setDecisionNotes] = useState("");
  const [approvedDueDate, setApprovedDueDate] = useState("");
  const [expiresAt, setExpiresAt] = useState("");

  const params = useMemo(() => {
    const next = new URLSearchParams();
    next.set("page", String(page));
    next.set("pageSize", "12");
    if (statusFilter) next.set("status", statusFilter);
    if (typeFilter) next.set("type", typeFilter);
    return next;
  }, [page, statusFilter, typeFilter]);

  const exceptionsQuery = useQuery({
    queryKey: ["exception-requests", page, statusFilter, typeFilter],
    queryFn: () => api.exceptionRequests(state?.token ?? "", params),
    enabled: Boolean(state?.token),
  });

  const selectedRequest = exceptionsQuery.data?.items.find((item) => item.id === selectedId) ?? null;

  const obligationQuery = useQuery({
    queryKey: ["exception-obligation-context", selectedRequest?.obligationId],
    queryFn: () => api.obligation(state?.token ?? "", selectedRequest?.obligationId ?? ""),
    enabled: Boolean(state?.token && selectedRequest?.obligationId),
  });

  const reviewMutation = useMutation({
    mutationFn: () =>
      api.reviewException(state?.token ?? "", selectedId ?? "", {
        decision,
        decisionNotes,
        approvedDueDate: decision === "Approved" && approvedDueDate ? approvedDueDate : undefined,
        expiresAt: decision === "Approved" && expiresAt ? `${expiresAt}T00:00:00Z` : undefined,
      }),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["exception-requests"] });
      if (selectedRequest?.obligationId) {
        await queryClient.invalidateQueries({ queryKey: ["obligation", selectedRequest.obligationId] });
      }
    },
  });

  const canReview = selectedRequest?.status === "Pending";
  const needsApprovedDueDate = selectedRequest?.type === "Extension";
  const needsExpiry = selectedRequest?.type === "TemporaryWaiver";

  return (
    <AuthGuard requiredPermission="exceptions.review">
      <div className="space-y-4">
        <section className="workspace-hero top-rule overflow-hidden">
          <div className="flex flex-wrap items-start justify-between gap-4 border-b border-border pb-5">
            <div>
              <p className="headline-kicker">Management Console</p>
              <h1 className="display-title mt-2 text-[2rem] text-slate-900">Exception Review Board</h1>
              <p className="mt-3 max-w-3xl text-sm leading-7 text-slate-600">
                Review extension and waiver requests with obligation context, due-date impact, and explicit approval
                conditions recorded for audit and timeline replay.
              </p>
            </div>
          </div>

          <div className="mt-5 grid gap-4 md:grid-cols-3">
            <div className={blockClass}>
              <div className="flex items-start justify-between gap-3">
                <div>
                  <p className="section-label">Request queue</p>
                  <p className="mt-3 text-3xl font-semibold tracking-[-0.03em] text-slate-900">{exceptionsQuery.data?.totalCount ?? 0}</p>
                  <p className="mt-2 text-sm text-slate-500">Open exception records matching the current filter.</p>
                </div>
                <div className="rounded-lg bg-blue-50 p-2 text-blue-700">
                  <ClockArrowUp className="h-4 w-4" />
                </div>
              </div>
            </div>
            <div className={blockClass}>
              <div className="flex items-start justify-between gap-3">
                <div>
                  <p className="section-label">Decision logic</p>
                  <p className="mt-3 text-sm font-medium text-slate-900">Approved due logic</p>
                  <p className="mt-2 text-sm text-slate-500">Extensions can move due dates. Temporary waivers require expiry.</p>
                </div>
                <div className="rounded-lg bg-amber-50 p-2 text-amber-700">
                  <CalendarRange className="h-4 w-4" />
                </div>
              </div>
            </div>
            <div className={blockClass}>
              <div className="flex items-start justify-between gap-3">
                <div>
                  <p className="section-label">Control posture</p>
                  <p className="mt-3 text-sm font-medium text-slate-900">Manager review required</p>
                  <p className="mt-2 text-sm text-slate-500">Decision notes are immutable workflow evidence after submission.</p>
                </div>
                <div className="rounded-lg bg-indigo-50 p-2 text-indigo-700">
                  <ShieldCheck className="h-4 w-4" />
                </div>
              </div>
            </div>
          </div>
        </section>

        <div className="grid gap-4 xl:grid-cols-3">
          <Card className="xl:col-span-1">
            <CardHeader>
              <CardTitle>Incoming Requests</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3">
              <div className="grid gap-2 md:grid-cols-2 xl:grid-cols-1">
                <select
                  className={selectClass}
                  value={statusFilter}
                  onChange={(event) => {
                    setPage(1);
                    setStatusFilter(event.target.value);
                  }}
                >
                  {EXCEPTION_STATUSES.map((status) => (
                    <option key={status || "all-statuses"} value={status}>
                      {status || "All statuses"}
                    </option>
                  ))}
                </select>

                <select
                  className={selectClass}
                  value={typeFilter}
                  onChange={(event) => {
                    setPage(1);
                    setTypeFilter(event.target.value);
                  }}
                >
                  {EXCEPTION_TYPES.map((type) => (
                    <option key={type || "all-types"} value={type}>
                      {type || "All types"}
                    </option>
                  ))}
                </select>
              </div>

              {exceptionsQuery.isLoading ? <p className="text-sm text-muted-foreground">Loading exception queue...</p> : null}
              {exceptionsQuery.isError ? <p className="text-sm text-rose-600">Failed to load exception queue.</p> : null}

              {exceptionsQuery.data?.items.length ? (
                exceptionsQuery.data.items.map((item) => (
                  <button
                    key={item.id}
                    type="button"
                    onClick={() => {
                      setSelectedId(item.id);
                      setDecision("Approved");
                      setDecisionNotes(item.decisionNotes ?? "");
                      setApprovedDueDate(item.requestedDueDate ?? "");
                      setExpiresAt("");
                    }}
                    className="w-full rounded-xl border border-border bg-slate-50 p-4 text-left transition hover:border-blue-200 hover:bg-blue-50"
                  >
                    <div className="flex items-center justify-between gap-2">
                      <StatusPill value={item.type} />
                      <StatusPill value={item.status} />
                    </div>
                    <p className="mt-3 text-sm font-medium text-slate-900">{item.obligationTitle}</p>
                    <p className="mt-2 text-xs text-slate-500">{item.requestedBy}</p>
                    <p className="mt-2 line-clamp-2 text-xs leading-6 text-slate-600">{item.justification}</p>
                    <p className="mt-2 text-xs text-slate-500">
                      Requested due date: {item.requestedDueDate ? formatDate(item.requestedDueDate) : "No due-date change"}
                    </p>
                  </button>
                ))
              ) : (
                !exceptionsQuery.isLoading && <EmptyState title="Queue clear" description="No exception requests match the current filters." />
              )}

              {exceptionsQuery.data ? (
                <div className="flex items-center justify-between text-xs text-slate-500">
                  <Button variant="secondary" disabled={page <= 1} onClick={() => setPage((current) => current - 1)}>
                    Previous
                  </Button>
                  <span>{exceptionsQuery.data.page}/{exceptionsQuery.data.totalPages}</span>
                  <Button
                    variant="secondary"
                    disabled={page >= exceptionsQuery.data.totalPages}
                    onClick={() => setPage((current) => current + 1)}
                  >
                    Next
                  </Button>
                </div>
              ) : null}
            </CardContent>
          </Card>

          <Card className="xl:col-span-2">
            <CardHeader>
              <CardTitle>Decision Workspace</CardTitle>
            </CardHeader>
            <CardContent className="space-y-4">
              {!selectedRequest ? <p className="text-sm text-muted-foreground">Select a request to inspect the operational context.</p> : null}

              {selectedRequest ? (
                <>
                  <div className={blockClass}>
                    <div className="flex flex-wrap items-center justify-between gap-3">
                      <div>
                        <p className="text-sm font-medium text-slate-900">{selectedRequest.obligationTitle}</p>
                        <p className="mt-2 text-xs text-slate-500">Requested by {selectedRequest.requestedBy} on {formatDate(selectedRequest.createdAt)}</p>
                      </div>
                      <div className="flex items-center gap-2">
                        <StatusPill value={selectedRequest.type} />
                        <StatusPill value={selectedRequest.status} />
                      </div>
                    </div>

                    <div className="mt-4 grid gap-3 md:grid-cols-3">
                      <div>
                        <p className="section-label">Original Due</p>
                        <p className="mt-2 text-sm text-slate-900">{formatDate(selectedRequest.originalDueDate)}</p>
                      </div>
                      <div>
                        <p className="section-label">Requested Due</p>
                        <p className="mt-2 text-sm text-slate-900">{selectedRequest.requestedDueDate ? formatDate(selectedRequest.requestedDueDate) : "Not applicable"}</p>
                      </div>
                      <div>
                        <p className="section-label">Approver</p>
                        <p className="mt-2 text-sm text-slate-900">{selectedRequest.approverName ?? "Unassigned"}</p>
                      </div>
                    </div>

                    <div className="mt-4 rounded-lg border border-border bg-white p-4">
                      <p className="section-label">Business Justification</p>
                      <p className="mt-2 text-sm leading-7 text-slate-600">{selectedRequest.justification}</p>
                    </div>
                  </div>

                  {obligationQuery.data ? (
                    <div className={blockClass}>
                      <p className="section-label">Linked Obligation Context</p>
                      <div className="mt-3 grid gap-3 md:grid-cols-3">
                        <div>
                          <p className="section-label">Contract</p>
                          <p className="mt-2 text-sm text-slate-900">{obligationQuery.data.contractTitle}</p>
                        </div>
                        <div>
                          <p className="section-label">Owner</p>
                          <p className="mt-2 text-sm text-slate-900">{obligationQuery.data.ownerName}</p>
                        </div>
                        <div>
                          <p className="section-label">Status</p>
                          <div className="mt-2">
                            <StatusPill value={obligationQuery.data.status} />
                          </div>
                        </div>
                      </div>
                      <p className="mt-3 text-xs text-slate-600">
                        Current due date {formatDate(obligationQuery.data.dueDate)} · Requires evidence: {obligationQuery.data.requiresEvidence ? "Yes" : "No"}
                      </p>
                    </div>
                  ) : null}

                  <div className={blockClass}>
                    <p className="section-label">Review Decision</p>

                    <div className="mt-3 grid gap-3 md:grid-cols-2">
                      <div>
                        <label className="mb-2 block section-label">Decision</label>
                        <select className={selectClass} value={decision} onChange={(event) => setDecision(event.target.value as "Approved" | "Rejected")} disabled={!canReview}>
                          <option value="Approved">Approve</option>
                          <option value="Rejected">Reject</option>
                        </select>
                      </div>

                      {decision === "Approved" && needsApprovedDueDate ? (
                        <div>
                          <label className="mb-2 block section-label">Approved Due Date</label>
                          <Input type="date" value={approvedDueDate} onChange={(event) => setApprovedDueDate(event.target.value)} disabled={!canReview} />
                        </div>
                      ) : null}

                      {decision === "Approved" && needsExpiry ? (
                        <div>
                          <label className="mb-2 block section-label">Waiver Expiration</label>
                          <Input type="date" value={expiresAt} onChange={(event) => setExpiresAt(event.target.value)} disabled={!canReview} />
                        </div>
                      ) : null}
                    </div>

                    <div className="mt-3">
                      <label className="mb-2 block section-label">Decision Notes</label>
                      <Textarea
                        value={decisionNotes}
                        onChange={(event) => setDecisionNotes(event.target.value)}
                        placeholder="Capture rationale, conditions, and follow-up expectations."
                        disabled={!canReview}
                      />
                    </div>

                    {!canReview ? (
                      <div className="mt-3 rounded-lg border border-border bg-white px-4 py-3 text-xs text-slate-500">
                        This request has already been decided. Use the audit trail and obligation timeline for immutable history.
                      </div>
                    ) : null}

                    {reviewMutation.isError ? <p className="mt-3 text-xs text-rose-600">Failed to record exception decision.</p> : null}

                    <Button className="mt-4" onClick={() => reviewMutation.mutate()} disabled={!canReview || reviewMutation.isPending}>
                      {reviewMutation.isPending ? "Recording decision..." : "Record Decision"}
                    </Button>
                  </div>
                </>
              ) : null}
            </CardContent>
          </Card>
        </div>
      </div>
    </AuthGuard>
  );
}
