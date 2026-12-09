"use client";
// Present renewal exposure and negotiation state for management review.

import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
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

const NEGOTIATION_STATUSES = ["NotStarted", "Planned", "InNegotiation", "Escalated", "Renewed", "Terminated"] as const;

export default function OversightRenewalsPage() {
  const { state } = useAuth();
  const queryClient = useQueryClient();

  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState("");
  const [page, setPage] = useState(1);
  const [selectedId, setSelectedId] = useState<string | null>(null);

  const [nextStatus, setNextStatus] = useState("InNegotiation");
  const [riskNotes, setRiskNotes] = useState("");
  const [nextAction, setNextAction] = useState("");
  const [ownerId, setOwnerId] = useState("");

  const [reviewOutcome, setReviewOutcome] = useState("Proceed");
  const [reviewNotes, setReviewNotes] = useState("");

  const params = useMemo(() => {
    const next = new URLSearchParams();
    next.set("page", String(page));
    next.set("pageSize", "12");
    next.set("sortDirection", "asc");
    if (search.trim()) {
      next.set("search", search.trim());
    }
    if (statusFilter) {
      next.set("negotiationStatus", statusFilter);
    }
    return next;
  }, [page, search, statusFilter]);

  const renewalsQuery = useQuery({
    queryKey: ["renewals", page, search, statusFilter],
    queryFn: () => api.renewals(state?.token ?? "", params),
    enabled: Boolean(state?.token),
  });

  const usersQuery = useQuery({
    queryKey: ["admin-users"],
    queryFn: () => api.users(state?.token ?? ""),
    enabled: Boolean(state?.token),
  });

  const selectedRenewal = renewalsQuery.data?.items.find((item) => item.id === selectedId) ?? null;

  const reviewsQuery = useQuery({
    queryKey: ["renewal-reviews", selectedId],
    queryFn: () => api.renewalReviews(state?.token ?? "", selectedId ?? ""),
    enabled: Boolean(state?.token && selectedId),
  });

  const updateMutation = useMutation({
    mutationFn: () =>
      api.updateRenewal(state?.token ?? "", selectedId ?? "", {
        negotiationStatus: nextStatus,
        riskNotes,
        nextAction,
        renewalOwnerUserId: ownerId || undefined,
      }),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["renewals"] });
      if (selectedId) {
        await queryClient.invalidateQueries({ queryKey: ["renewal-reviews", selectedId] });
      }
    },
  });

  const addReviewMutation = useMutation({
    mutationFn: () => api.addRenewalReview(state?.token ?? "", selectedId ?? "", reviewOutcome, reviewNotes),
    onSuccess: async () => {
      setReviewNotes("");
      await queryClient.invalidateQueries({ queryKey: ["renewal-reviews", selectedId] });
    },
  });

  return (
    <AuthGuard requiredPermission="renewals.read">
      <div className="space-y-5">
      <div>
        <p className="headline-kicker">Management Console</p>
        <h1 className="display-title text-4xl leading-none text-slate-900">Renewal Governance</h1>
        <p className="mt-1 text-sm text-slate-600">Track notice windows, update negotiation status, and maintain renewal review notes.</p>
      </div>

      <div className="grid gap-4 xl:grid-cols-3">
        <Card className="xl:col-span-1">
          <CardHeader>
            <CardTitle>Renewal Pipeline</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            <Input
              value={search}
              onChange={(event) => {
                setPage(1);
                setSearch(event.target.value);
              }}
              placeholder="Search contract or counterparty"
            />

            <select
              className="w-full rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900"
              value={statusFilter}
              onChange={(event) => {
                setPage(1);
                setStatusFilter(event.target.value);
              }}
            >
              <option value="">All statuses</option>
              {NEGOTIATION_STATUSES.map((status) => (
                <option key={status} value={status}>{status}</option>
              ))}
            </select>

            {renewalsQuery.isLoading ? <p className="text-sm text-muted-foreground">Loading renewals...</p> : null}
            {renewalsQuery.isError ? <p className="text-sm text-rose-600">Failed to load renewals.</p> : null}

            {renewalsQuery.data?.items.length ? (
              renewalsQuery.data.items.map((item) => (
                <button
                  type="button"
                  key={item.id}
                  onClick={() => {
                    setSelectedId(item.id);
                    setNextStatus(item.negotiationStatus);
                    setRiskNotes(item.riskNotes ?? "");
                    setNextAction("");
                    setOwnerId("");
                  }}
                  className="w-full rounded-lg border border-border/60 bg-slate-50 p-3 text-left transition hover:border-blue-200"
                >
                  <div className="flex items-center justify-between gap-2">
                    <p className="text-sm font-medium text-slate-900">{item.contractTitle}</p>
                    <StatusPill value={item.negotiationStatus} />
                  </div>
                  <p className="mt-1 text-xs text-muted-foreground">{item.counterpartyName}</p>
                  <p className={"mt-1 text-xs " + (item.daysUntilNotice <= 21 ? "text-rose-600" : "text-slate-600")}>Notice in {item.daysUntilNotice} days</p>
                </button>
              ))
            ) : (
              !renewalsQuery.isLoading && <EmptyState title="No renewals" description="No records match your current filters." />
            )}

            {renewalsQuery.data ? (
              <div className="flex items-center justify-between text-xs text-slate-600">
                <Button variant="secondary" disabled={page <= 1} onClick={() => setPage((current) => current - 1)}>Previous</Button>
                <span>{renewalsQuery.data.page}/{renewalsQuery.data.totalPages}</span>
                <Button variant="secondary" disabled={page >= renewalsQuery.data.totalPages} onClick={() => setPage((current) => current + 1)}>Next</Button>
              </div>
            ) : null}
          </CardContent>
        </Card>

        <Card className="xl:col-span-2">
          <CardHeader>
            <CardTitle>Renewal Detail and Updates</CardTitle>
          </CardHeader>
          <CardContent className="space-y-4">
            {!selectedRenewal ? <p className="text-sm text-muted-foreground">Select a renewal record to manage negotiation status and ownership.</p> : null}

            {selectedRenewal ? (
              <>
                <div className="rounded-lg border border-border/60 bg-slate-50 p-3">
                  <p className="text-sm font-medium text-slate-900">{selectedRenewal.contractTitle}</p>
                  <p className="text-xs text-muted-foreground">{selectedRenewal.counterpartyName}</p>
                  <div className="mt-2 grid gap-2 text-xs text-slate-600 md:grid-cols-3">
                    <p>Notice deadline: {formatDate(selectedRenewal.noticeDeadline)}</p>
                    <p>Window: {formatDate(selectedRenewal.renewalWindowStart)} to {formatDate(selectedRenewal.renewalWindowEnd)}</p>
                    <p>Owner: {selectedRenewal.renewalOwnerName}</p>
                  </div>
                </div>

                <div className="grid gap-3 md:grid-cols-2">
                  <div>
                    <label className="mb-1 block text-xs uppercase tracking-wide text-muted-foreground">Negotiation Status</label>
                    <select className="w-full rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900" value={nextStatus} onChange={(event) => setNextStatus(event.target.value)}>
                      {NEGOTIATION_STATUSES.map((status) => (
                        <option key={status} value={status}>{status}</option>
                      ))}
                    </select>
                  </div>

                  <div>
                    <label className="mb-1 block text-xs uppercase tracking-wide text-muted-foreground">Renewal Owner</label>
                    <select className="w-full rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900" value={ownerId} onChange={(event) => setOwnerId(event.target.value)}>
                      <option value="">Use current owner</option>
                      {usersQuery.data?.map((user) => (
                        <option key={user.id} value={user.id}>{user.fullName}</option>
                      ))}
                    </select>
                  </div>
                </div>

                <div>
                  <label className="mb-1 block text-xs uppercase tracking-wide text-muted-foreground">Risk Notes</label>
                  <Textarea value={riskNotes} onChange={(event) => setRiskNotes(event.target.value)} placeholder="Document renewal risk exposure" />
                </div>

                <div>
                  <label className="mb-1 block text-xs uppercase tracking-wide text-muted-foreground">Next Action</label>
                  <Input value={nextAction} onChange={(event) => setNextAction(event.target.value)} placeholder="e.g. Escalate pricing to finance committee" />
                </div>

                {updateMutation.isError ? <p className="text-xs text-rose-600">Failed to update renewal record.</p> : null}

                <Button onClick={() => updateMutation.mutate()} disabled={updateMutation.isPending}>
                  {updateMutation.isPending ? "Saving..." : "Save Renewal Update"}
                </Button>

                <div className="rounded-lg border border-border/60 bg-slate-50 p-3">
                  <p className="text-xs uppercase tracking-wide text-muted-foreground">Add Renewal Review Note</p>
                  <div className="mt-2 grid gap-2 md:grid-cols-3">
                    <select className="rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900" value={reviewOutcome} onChange={(event) => setReviewOutcome(event.target.value)}>
                      <option value="Proceed">Proceed</option>
                      <option value="Escalate">Escalate</option>
                      <option value="Block">Block</option>
                    </select>
                    <div className="md:col-span-2">
                      <Input value={reviewNotes} onChange={(event) => setReviewNotes(event.target.value)} placeholder="Review note" />
                    </div>
                  </div>
                  <Button className="mt-2" variant="secondary" onClick={() => addReviewMutation.mutate()} disabled={addReviewMutation.isPending}>
                    {addReviewMutation.isPending ? "Adding note..." : "Add Review Note"}
                  </Button>
                </div>
              </>
            ) : null}
          </CardContent>
        </Card>
      </div>

      <Card>
        <CardHeader>
          <CardTitle>Renewal Review History</CardTitle>
        </CardHeader>
        <CardContent>
          {reviewsQuery.isLoading ? <p className="text-sm text-muted-foreground">Loading review notes...</p> : null}
          {reviewsQuery.isError ? <p className="text-sm text-rose-600">Failed to load review notes.</p> : null}

          {reviewsQuery.data?.length ? (
            <div className="space-y-2">
              {reviewsQuery.data.map((item) => (
                <div key={item.id} className="rounded-lg border border-border/60 bg-slate-50 p-3">
                  <div className="flex items-center justify-between gap-2">
                    <p className="text-sm font-medium text-slate-900">{item.reviewerName}</p>
                    <StatusPill value={item.outcome === "Escalate" ? "Escalated" : item.outcome === "Block" ? "Terminated" : "Planned"} />
                  </div>
                  <p className="mt-1 text-sm text-slate-600">{item.notes}</p>
                  <p className="mt-1 text-xs text-muted-foreground">{formatDate(item.reviewedAt)}</p>
                </div>
              ))}
            </div>
          ) : (
            selectedId && !reviewsQuery.isLoading ? <EmptyState title="No reviews" description="No renewal review notes for this record yet." /> : null
          )}
        </CardContent>
      </Card>
      </div>
    </AuthGuard>
  );
}
