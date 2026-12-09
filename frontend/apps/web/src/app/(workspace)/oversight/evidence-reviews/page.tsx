"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { FileSearch, ShieldCheck, Stamp } from "lucide-react";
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

const blockClass = "rounded-xl border border-border bg-slate-50 p-4";
const selectClass = "w-full rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900 focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/15";

// Keep the review queue and selected evidence visible together when making a decision.
export default function OversightEvidenceReviewsPage() {
  const { state } = useAuth();
  const queryClient = useQueryClient();

  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [decision, setDecision] = useState<"Approved" | "Rejected">("Approved");
  const [notes, setNotes] = useState("");
  const [rejectionReason, setRejectionReason] = useState("");

  const queueQuery = useQuery({
    queryKey: ["evidence-queue"],
    queryFn: () => api.evidenceQueue(state?.token ?? ""),
    enabled: Boolean(state?.token),
  });

  // Select the first pending item when the reviewer has not explicitly picked a submission.
  const activeSelectedId = selectedId ?? queueQuery.data?.[0]?.id ?? null;
  const selectedSubmission = queueQuery.data?.find((item) => item.id === activeSelectedId) ?? null;

  // Key review history to the active submission rather than sharing one history result across the queue.
  const historyQuery = useQuery({
    queryKey: ["evidence-history", activeSelectedId],
    queryFn: () => api.evidenceReviewHistory(state?.token ?? "", activeSelectedId ?? ""),
    enabled: Boolean(state?.token && activeSelectedId),
  });

  const obligationQuery = useQuery({
    queryKey: ["obligation", selectedSubmission?.obligationId],
    queryFn: () => api.obligation(state?.token ?? "", selectedSubmission?.obligationId ?? ""),
    enabled: Boolean(state?.token && selectedSubmission?.obligationId),
  });

  const reviewMutation = useMutation({
    mutationFn: () =>
      api.reviewEvidence(state?.token ?? "", activeSelectedId ?? "", decision, notes, decision === "Rejected" ? rejectionReason : undefined),
    onSuccess: async () => {
      setNotes("");
      setRejectionReason("");
      // Refresh affected reads after the server commits the decision, including the portfolio backlog.
      await queryClient.invalidateQueries({ queryKey: ["evidence-queue"] });
      await queryClient.invalidateQueries({ queryKey: ["management-dashboard"] });
      if (activeSelectedId) {
        await queryClient.invalidateQueries({ queryKey: ["evidence-history", activeSelectedId] });
      }
      setSelectedId(null);
    },
  });

  return (
    <AuthGuard requiredPermission="evidence.review">
      <div className="space-y-4">
        <section className="workspace-hero top-rule overflow-hidden">
          <div className="flex flex-wrap items-start justify-between gap-4 border-b border-border pb-5">
            <div>
              <p className="headline-kicker">Management Console</p>
              <h1 className="display-title mt-2 text-[2rem] text-slate-900">Evidence Review Workspace</h1>
              <p className="mt-3 max-w-3xl text-sm leading-7 text-slate-600">
                Review completion evidence with obligation context, recorded rationale, and a visible remediation loop
                when submissions are rejected.
              </p>
            </div>
          </div>

          <div className="mt-5 grid gap-4 md:grid-cols-3">
            <div className={blockClass}>
              <div className="flex items-start justify-between gap-3">
                <div>
                  <p className="section-label">Queue size</p>
                  <p className="mt-3 text-3xl font-semibold tracking-[-0.03em] text-slate-900">{queueQuery.data?.length ?? 0}</p>
                  <p className="mt-2 text-sm text-slate-500">Pending evidence submissions awaiting decision.</p>
                </div>
                <div className="rounded-lg bg-blue-50 p-2 text-blue-700">
                  <FileSearch className="h-4 w-4" />
                </div>
              </div>
            </div>
            <div className={blockClass}>
              <div className="flex items-start justify-between gap-3">
                <div>
                  <p className="section-label">Decision mode</p>
                  <p className="mt-3 text-sm font-medium text-slate-900">Approve or reject</p>
                  <p className="mt-2 text-sm text-slate-500">Both outcomes preserve note history and reviewer identity.</p>
                </div>
                <div className="rounded-lg bg-slate-200 p-2 text-slate-700">
                  <Stamp className="h-4 w-4" />
                </div>
              </div>
            </div>
            <div className={blockClass}>
              <div className="flex items-start justify-between gap-3">
                <div>
                  <p className="section-label">Control posture</p>
                  <p className="mt-3 text-sm font-medium text-slate-900">Review-bound completion</p>
                  <p className="mt-2 text-sm text-slate-500">Evidence can complete an obligation only after reviewer approval.</p>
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
              <CardTitle>Pending Submissions</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3">
              {queueQuery.isLoading ? <p className="text-sm text-muted-foreground">Loading queue...</p> : null}
              {queueQuery.isError ? <p className="text-sm text-rose-600">Failed to load evidence queue.</p> : null}

              {queueQuery.data?.length ? (
                queueQuery.data.map((item) => (
                  <button
                    key={item.id}
                    type="button"
                    onClick={() => setSelectedId(item.id)}
                    className="w-full rounded-xl border border-border bg-slate-50 p-4 text-left transition hover:border-blue-200 hover:bg-blue-50"
                  >
                    <div className="flex items-center justify-between gap-2">
                      <p className="text-sm font-medium text-slate-900">{item.obligationTitle}</p>
                      <StatusPill value={item.reviewStatus} />
                    </div>
                    <p className="mt-2 text-xs text-slate-600">{item.fileName}</p>
                    <p className="mt-2 text-xs text-slate-500">{item.submittedBy} · {formatDate(item.submittedAt)}</p>
                  </button>
                ))
              ) : (
                !queueQuery.isLoading && <EmptyState title="Queue clear" description="No pending evidence reviews right now." />
              )}
            </CardContent>
          </Card>

          <Card className="xl:col-span-2">
            <CardHeader>
              <CardTitle>Review Decision</CardTitle>
            </CardHeader>
            <CardContent className="space-y-4">
              {!selectedSubmission ? <p className="text-sm text-muted-foreground">Select a submission to start review.</p> : null}

              {selectedSubmission ? (
                <>
                  <div className={blockClass}>
                    <p className="text-sm font-medium text-slate-900">{selectedSubmission.obligationTitle}</p>
                    <p className="mt-2 text-xs text-slate-500">Submitted by {selectedSubmission.submittedBy} · {formatDate(selectedSubmission.submittedAt)}</p>
                    <p className="mt-2 text-xs text-slate-600">Evidence URI: {selectedSubmission.evidenceUri}</p>
                  </div>

                  {obligationQuery.data ? (
                    <div className={blockClass}>
                      <p className="section-label">Obligation Context</p>
                      <p className="mt-2 text-sm font-medium text-slate-900">{obligationQuery.data.contractTitle} · {obligationQuery.data.ownerName}</p>
                      <p className="mt-2 text-xs text-slate-600">
                        Due {formatDate(obligationQuery.data.dueDate)} · Requires Evidence: {obligationQuery.data.requiresEvidence ? "Yes" : "No"}
                      </p>
                      <div className="mt-3 flex items-center gap-2">
                        <StatusPill value={obligationQuery.data.status} />
                        <p className="text-xs text-slate-500">Severity/Impact: {obligationQuery.data.severityScore}/{obligationQuery.data.impactScore}</p>
                      </div>
                    </div>
                  ) : null}

                  <div className="grid gap-3 md:grid-cols-2">
                    <div>
                      <label className="mb-2 block section-label">Decision</label>
                      <select className={selectClass} value={decision} onChange={(event) => setDecision(event.target.value as "Approved" | "Rejected") }>
                        <option value="Approved">Approve</option>
                        <option value="Rejected">Reject</option>
                      </select>
                    </div>

                    <div>
                      <label className="mb-2 block section-label">Reviewer Note</label>
                      <Input value={notes} onChange={(event) => setNotes(event.target.value)} placeholder="Decision rationale" />
                    </div>
                  </div>

                  {decision === "Rejected" ? (
                    <div>
                      <label className="mb-2 block section-label">Rejection Reason</label>
                      <Textarea value={rejectionReason} onChange={(event) => setRejectionReason(event.target.value)} placeholder="State what remediation is required" />
                    </div>
                  ) : null}

                  {reviewMutation.isError ? <p className="text-xs text-rose-600">Review decision failed. Check required fields.</p> : null}

                  <Button className="w-full" onClick={() => reviewMutation.mutate()} disabled={reviewMutation.isPending}>
                    {reviewMutation.isPending ? "Submitting review..." : "Submit Review Decision"}
                  </Button>
                </>
              ) : null}
            </CardContent>
          </Card>
        </div>

        <Card>
          <CardHeader>
            <CardTitle>Review History</CardTitle>
          </CardHeader>
          <CardContent>
            {historyQuery.isLoading ? <p className="text-sm text-muted-foreground">Loading history...</p> : null}
            {historyQuery.isError ? <p className="text-sm text-rose-600">Failed to load review history.</p> : null}

            {historyQuery.data?.length ? (
              <div className="space-y-3">
                {historyQuery.data.map((review) => (
                  <div key={review.id} className={blockClass}>
                    <div className="flex items-center justify-between gap-3">
                      <p className="text-sm font-medium text-slate-900">{review.reviewerName}</p>
                      <StatusPill value={review.decision} />
                    </div>
                    <p className="mt-2 text-sm leading-7 text-slate-600">{review.notes || "No note provided."}</p>
                    {review.rejectionReason ? <p className="mt-2 text-xs text-rose-600">{review.rejectionReason}</p> : null}
                    <p className="mt-2 text-xs text-slate-500">{formatDate(review.reviewedAt)}</p>
                  </div>
                ))}
              </div>
            ) : (
              selectedId && !historyQuery.isLoading ? <EmptyState title="No review history" description="This submission has not been reviewed yet." /> : null
            )}
          </CardContent>
        </Card>
      </div>
    </AuthGuard>
  );
}
