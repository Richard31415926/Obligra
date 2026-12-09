"use client";

import { useMemo, useState } from "react";
import { useParams } from "next/navigation";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { CalendarSync, FileBadge2, GitBranch, History, ShieldCheck } from "lucide-react";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { Button } from "@/components/ui/button";
import { StatusPill } from "@/components/workspace/status-pill";
import { EmptyState } from "@/components/workspace/empty-state";
import { formatDate, formatMetadataText } from "@/lib/utils";
import { useAuth } from "@/lib/auth-context";
import { api } from "@/lib/api";

const statuses = [
  "Active",
  "InProgress",
  "AwaitingEvidence",
  "UnderReview",
  "Satisfied",
  "Overdue",
  "AtRisk",
  "Breached",
  "Waived",
  "Closed",
] as const;

const exceptionTypes = ["Extension", "TemporaryWaiver", "PermanentWaiver"] as const;
const blockClass = "rounded-xl border border-border bg-slate-50 p-4";
const selectClass = "w-full rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900 focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/15";

// Show recurrence and evidence context alongside the current obligation state.
export default function ObligationDetailPage() {
  const params = useParams<{ id: string }>();
  const { state } = useAuth();
  const queryClient = useQueryClient();

  const [nextStatus, setNextStatus] = useState<string | null>(null);
  const [statusNotes, setStatusNotes] = useState("");

  const [evidenceUri, setEvidenceUri] = useState("");
  const [fileName, setFileName] = useState("");
  const [mimeType, setMimeType] = useState("application/pdf");
  const [evidenceNotes, setEvidenceNotes] = useState("");

  const [exceptionType, setExceptionType] = useState<(typeof exceptionTypes)[number]>("Extension");
  const [requestedDueDate, setRequestedDueDate] = useState("");
  const [exceptionReason, setExceptionReason] = useState("");

  const [commentBody, setCommentBody] = useState("");

  const obligationQuery = useQuery({
    queryKey: ["obligation", params.id],
    queryFn: () => api.obligation(state?.token ?? "", params.id),
    enabled: Boolean(state?.token && params.id),
  });

  const evidenceParams = useMemo(() => {
    const next = new URLSearchParams();
    next.set("page", "1");
    next.set("pageSize", "20");
    next.set("obligationId", params.id);
    return next;
  }, [params.id]);

  const evidenceQuery = useQuery({
    queryKey: ["evidence-submissions", params.id],
    queryFn: () => api.evidenceSubmissions(state?.token ?? "", evidenceParams),
    enabled: Boolean(state?.token && params.id),
  });

  const exceptionParams = useMemo(() => {
    const next = new URLSearchParams();
    next.set("page", "1");
    next.set("pageSize", "20");
    next.set("obligationId", params.id);
    return next;
  }, [params.id]);

  const exceptionsQuery = useQuery({
    queryKey: ["exceptions", params.id],
    queryFn: () => api.exceptionRequests(state?.token ?? "", exceptionParams),
    enabled: Boolean(state?.token && params.id),
  });

  const updateStatusMutation = useMutation({
    mutationFn: () =>
      api.updateObligationStatus(state?.token ?? "", params.id, nextStatus ?? obligationQuery.data?.status ?? "InProgress", statusNotes),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["obligation", params.id] });
      await queryClient.invalidateQueries({ queryKey: ["obligations"] });
      setStatusNotes("");
      setNextStatus(null);
    },
  });

  const submitEvidenceMutation = useMutation({
    mutationFn: () =>
      api.submitEvidence(state?.token ?? "", {
        obligationId: params.id,
        evidenceUri,
        fileName,
        mimeType,
        notes: evidenceNotes,
      }),
    onSuccess: async () => {
      setEvidenceUri("");
      setFileName("");
      setEvidenceNotes("");
      await queryClient.invalidateQueries({ queryKey: ["evidence-submissions", params.id] });
      await queryClient.invalidateQueries({ queryKey: ["obligation", params.id] });
    },
  });

  const exceptionMutation = useMutation({
    mutationFn: () =>
      api.createExceptionRequest(state?.token ?? "", {
        obligationId: params.id,
        type: exceptionType,
        requestedDueDate: requestedDueDate || undefined,
        justification: exceptionReason,
      }),
    onSuccess: async () => {
      setRequestedDueDate("");
      setExceptionReason("");
      await queryClient.invalidateQueries({ queryKey: ["exceptions", params.id] });
      await queryClient.invalidateQueries({ queryKey: ["obligation", params.id] });
    },
  });

  const addCommentMutation = useMutation({
    mutationFn: () => api.addObligationComment(state?.token ?? "", params.id, commentBody),
    onSuccess: async () => {
      setCommentBody("");
      await queryClient.invalidateQueries({ queryKey: ["obligation", params.id] });
    },
  });

  if (obligationQuery.isLoading) {
    return <p className="text-sm text-muted-foreground">Loading obligation detail...</p>;
  }

  if (obligationQuery.isError || !obligationQuery.data) {
    return <p className="text-sm text-rose-600">Obligation detail could not be loaded.</p>;
  }

  const obligation = obligationQuery.data;
  const selectedStatus = nextStatus ?? obligation.status;

  return (
    <div className="space-y-4">
      <section className="workspace-hero top-rule overflow-hidden">
        <div className="flex flex-wrap items-start justify-between gap-4 border-b border-border pb-5">
          <div>
            <p className="headline-kicker">Obligation Detail</p>
            <div className="mt-2 flex flex-wrap items-center gap-2">
              <h1 className="display-title text-[2rem] text-slate-900">{obligation.title}</h1>
              <StatusPill value={obligation.status} />
            </div>
            <p className="mt-3 text-sm text-slate-600">
              {obligation.contractTitle} · {obligation.category}
            </p>
            <p className="mt-3 max-w-4xl text-sm leading-7 text-slate-600">{obligation.description}</p>
          </div>
          <div className="rounded-xl border border-slate-200 bg-slate-50 px-4 py-4 text-sm text-slate-700">
            <p className="section-label">Ownership</p>
            <p className="mt-2 font-medium text-slate-900">{obligation.ownerName}</p>
            <p className="mt-1 text-xs text-slate-500">Reviewer: {obligation.reviewerName ?? "Unassigned"}</p>
            <p className="mt-1 text-xs text-slate-500">Due date: {formatDate(obligation.dueDate)}</p>
          </div>
        </div>

        <div className="mt-5 grid gap-4 md:grid-cols-3">
          <div className={blockClass}>
            <div className="flex items-start justify-between gap-3">
              <div>
                <p className="section-label">Owner</p>
                <p className="mt-2 text-sm font-medium text-slate-900">{obligation.ownerName}</p>
                <p className="mt-2 text-xs text-slate-500">Reviewer: {obligation.reviewerName ?? "Unassigned"}</p>
              </div>
              <div className="rounded-lg bg-blue-50 p-2 text-blue-700">
                <ShieldCheck className="h-4 w-4" />
              </div>
            </div>
          </div>

          <div className={blockClass}>
            <div className="flex items-start justify-between gap-3">
              <div>
                <p className="section-label">Due logic</p>
                <p className="mt-2 text-sm font-medium text-slate-900">{formatDate(obligation.dueDate)}</p>
                <p className="mt-2 text-xs text-slate-500">{obligation.isRecurring ? obligation.recurrenceRule : "One-off obligation"}</p>
              </div>
              <div className="rounded-lg bg-amber-50 p-2 text-amber-700">
                <CalendarSync className="h-4 w-4" />
              </div>
            </div>
          </div>

          <div className={blockClass}>
            <div className="flex items-start justify-between gap-3">
              <div>
                <p className="section-label">Evidence posture</p>
                <p className="mt-2 text-sm font-medium text-slate-900">{obligation.requiresEvidence ? "Required" : "Not required"}</p>
                <p className="mt-2 text-xs text-slate-500">Severity {obligation.severityScore} · Impact {obligation.impactScore}</p>
              </div>
              <div className="rounded-lg bg-indigo-50 p-2 text-indigo-700">
                <FileBadge2 className="h-4 w-4" />
              </div>
            </div>
          </div>
        </div>
      </section>

      <div className="grid gap-4 xl:grid-cols-3">
        <Card className="xl:col-span-2">
          <CardHeader>
            <CardTitle>Execution Context</CardTitle>
          </CardHeader>
          <CardContent className="space-y-4 text-sm text-slate-700">
            <div className="grid gap-4 md:grid-cols-2">
              <div className={blockClass}>
                <p className="section-label">Due Date</p>
                <p className="mt-2 text-sm font-medium text-slate-900">{formatDate(obligation.dueDate)}</p>
              </div>
              <div className={blockClass}>
                <p className="section-label">Recurrence</p>
                <p className="mt-2 text-sm font-medium text-slate-900">{obligation.isRecurring ? obligation.recurrenceRule : "One-off obligation"}</p>
              </div>
            </div>

            {obligation.failureImpact ? (
              <div className="rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm leading-7 text-amber-800">
                Failure Impact: {obligation.failureImpact}
              </div>
            ) : null}

            {obligation.successCriteria ? (
              <div className="rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-sm leading-7 text-emerald-800">
                Success Criteria: {obligation.successCriteria}
              </div>
            ) : null}
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>Status Update</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            <select value={selectedStatus} onChange={(event) => setNextStatus(event.target.value)} className={selectClass}>
              {statuses.map((item) => (
                <option key={item} value={item}>
                  {item}
                </option>
              ))}
            </select>

            <Input value={statusNotes} onChange={(event) => setStatusNotes(event.target.value)} placeholder="Status note for audit history" />

            <Button className="w-full" onClick={() => updateStatusMutation.mutate()} disabled={updateStatusMutation.isPending}>
              {updateStatusMutation.isPending ? "Updating..." : "Update Status"}
            </Button>

            {updateStatusMutation.isError ? <p className="text-xs text-rose-600">Status update failed.</p> : null}
          </CardContent>
        </Card>
      </div>

      <div className="grid gap-4 xl:grid-cols-2">
        <Card>
          <CardHeader>
            <div className="flex items-center justify-between gap-3">
              <CardTitle>Cycle-Specific Status</CardTitle>
              <CalendarSync className="h-4 w-4 text-slate-500" />
            </div>
          </CardHeader>
          <CardContent className="space-y-3">
            {obligation.cycles.length ? (
              obligation.cycles.map((cycle) => (
                <div key={cycle.id} className={blockClass}>
                  <div className="flex items-center justify-between gap-3">
                    <p className="text-sm font-medium text-slate-900">{cycle.label}</p>
                    <StatusPill value={cycle.status} />
                  </div>
                  <p className="mt-2 text-xs text-slate-500">
                    Period {formatDate(cycle.periodStart)} to {formatDate(cycle.periodEnd)} · Due {formatDate(cycle.dueDate)}
                  </p>
                  <p className="mt-2 text-xs text-slate-600">Cycle risk score: {cycle.riskScore}</p>
                </div>
              ))
            ) : (
              <EmptyState title="No cycles generated" description="Recurring cycles will appear once generated." />
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <div className="flex items-center justify-between gap-3">
              <CardTitle>Dependency Indicators</CardTitle>
              <GitBranch className="h-4 w-4 text-slate-500" />
            </div>
          </CardHeader>
          <CardContent className="space-y-3">
            {obligation.dependencies.length === 0 ? (
              <EmptyState title="No dependencies" description="This obligation has no dependency blockers." />
            ) : (
              obligation.dependencies.map((dependency) => (
                <div key={dependency.dependencyId} className={blockClass}>
                  <p className="text-sm font-medium text-slate-900">{dependency.predecessorTitle}</p>
                  <div className="mt-3 flex items-center gap-2">
                    <StatusPill value={dependency.predecessorStatus} />
                    {dependency.isHardBlock ? <StatusPill value="AtRisk" /> : null}
                  </div>
                </div>
              ))
            )}
          </CardContent>
        </Card>
      </div>

      <div className="grid gap-4 xl:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle>Evidence Submissions</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            {obligation.requiresEvidence ? (
              <div className={blockClass}>
                <p className="section-label">Submit Evidence</p>
                <div className="mt-3 space-y-3">
                  <Input value={evidenceUri} onChange={(event) => setEvidenceUri(event.target.value)} placeholder="Evidence URI" />
                  <div className="grid gap-3 md:grid-cols-2">
                    <Input value={fileName} onChange={(event) => setFileName(event.target.value)} placeholder="File name" />
                    <Input value={mimeType} onChange={(event) => setMimeType(event.target.value)} placeholder="MIME type" />
                  </div>
                  <Textarea value={evidenceNotes} onChange={(event) => setEvidenceNotes(event.target.value)} placeholder="Submission notes" />
                  <Button variant="secondary" onClick={() => submitEvidenceMutation.mutate()} disabled={submitEvidenceMutation.isPending}>
                    {submitEvidenceMutation.isPending ? "Submitting..." : "Submit Evidence"}
                  </Button>
                  {submitEvidenceMutation.isError ? <p className="text-xs text-rose-600">Evidence submission failed.</p> : null}
                </div>
              </div>
            ) : null}

            {evidenceQuery.data?.items.length ? (
              evidenceQuery.data.items.map((item) => (
                <div key={item.id} className={blockClass}>
                  <div className="flex items-center justify-between gap-3">
                    <p className="text-sm font-medium text-slate-900">{item.fileName}</p>
                    <StatusPill value={item.reviewStatus} />
                  </div>
                  <p className="mt-2 text-xs text-slate-500">{item.submittedBy} · {formatDate(item.submittedAt)}</p>
                </div>
              ))
            ) : (
              <EmptyState title="No evidence submissions" description="Submitted evidence will appear here for this obligation." />
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>Exception Workflow</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            <div className={blockClass}>
              <p className="section-label">Request Extension / Waiver</p>
              <div className="mt-3 space-y-3">
                <select className={selectClass} value={exceptionType} onChange={(event) => setExceptionType(event.target.value as (typeof exceptionTypes)[number])}>
                  {exceptionTypes.map((item) => (
                    <option key={item} value={item}>{item}</option>
                  ))}
                </select>
                <Input type="date" value={requestedDueDate} onChange={(event) => setRequestedDueDate(event.target.value)} />
                <Textarea value={exceptionReason} onChange={(event) => setExceptionReason(event.target.value)} placeholder="Business justification" />
                <Button variant="secondary" onClick={() => exceptionMutation.mutate()} disabled={exceptionMutation.isPending}>
                  {exceptionMutation.isPending ? "Submitting..." : "Submit Exception Request"}
                </Button>
                {exceptionMutation.isError ? <p className="text-xs text-rose-600">Exception request failed.</p> : null}
              </div>
            </div>

            {exceptionsQuery.data?.items.length ? (
              exceptionsQuery.data.items.map((item) => (
                <div key={item.id} className={blockClass}>
                  <div className="flex items-center justify-between gap-3">
                    <StatusPill value={item.type} />
                    <StatusPill value={item.status} />
                  </div>
                  <p className="mt-2 text-xs text-slate-500">Requested by {item.requestedBy} · {formatDate(item.createdAt)}</p>
                  <p className="mt-2 text-xs leading-6 text-slate-600">{item.justification}</p>
                </div>
              ))
            ) : (
              <EmptyState title="No exception requests" description="Extension and waiver requests will be tracked here." />
            )}
          </CardContent>
        </Card>
      </div>

      <div className="grid gap-4 xl:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle>Comments</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            <Textarea value={commentBody} onChange={(event) => setCommentBody(event.target.value)} placeholder="Add a working comment" />
            <Button variant="secondary" onClick={() => addCommentMutation.mutate()} disabled={addCommentMutation.isPending || !commentBody.trim()}>
              {addCommentMutation.isPending ? "Adding..." : "Add Comment"}
            </Button>
            {addCommentMutation.isError ? <p className="text-xs text-rose-600">Failed to add comment.</p> : null}

            <div className="space-y-3">
              {obligation.comments.length ? (
                obligation.comments.map((comment) => (
                  <div key={comment.id} className={blockClass}>
                    <p className="text-sm leading-7 text-slate-900">{comment.body}</p>
                    <p className="mt-2 text-xs text-slate-500">{comment.createdBy} · {formatDate(comment.createdAt)}</p>
                  </div>
                ))
              ) : (
                <EmptyState title="No comments yet" description="Use comments to capture operational context and decisions." />
              )}
            </div>
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <div className="flex items-center justify-between gap-3">
              <CardTitle>History Timeline</CardTitle>
              <History className="h-4 w-4 text-slate-500" />
            </div>
          </CardHeader>
          <CardContent className="space-y-3">
            {obligation.timeline.length ? (
              obligation.timeline.map((item, index) => (
                <div key={item.timestamp + String(index)} className={blockClass}>
                  <p className="section-label">{item.event}</p>
                  <p className="mt-2 text-sm font-medium text-slate-900">{item.actor}</p>
                  <p className="mt-2 text-sm leading-7 text-slate-600">{formatMetadataText(item.details)}</p>
                  <p className="mt-2 text-xs text-slate-500">{formatDate(item.timestamp)}</p>
                </div>
              ))
            ) : (
              <EmptyState title="No timeline events" description="Status and workflow events will appear here." />
            )}
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
