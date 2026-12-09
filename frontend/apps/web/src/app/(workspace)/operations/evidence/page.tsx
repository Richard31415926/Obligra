"use client";
// Surface submission and review context in the execution workspace.

import { useMemo, useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { StatusPill } from "@/components/workspace/status-pill";
import { EmptyState } from "@/components/workspace/empty-state";
import { formatDate, humanizeEnum } from "@/lib/utils";
import { useAuth } from "@/lib/auth-context";
import { api } from "@/lib/api";

const submitEvidenceSchema = z.object({
  obligationId: z.string().min(1, "Select an obligation"),
  notes: z.string().min(3, "Add operational context"),
  evidenceUri: z.string().min(5, "Evidence URI is required"),
  fileName: z.string().min(3, "File name is required"),
  mimeType: z.string().min(3, "MIME type is required"),
});

type SubmitEvidenceForm = z.infer<typeof submitEvidenceSchema>;

export default function OperationsEvidencePage() {
  const { state } = useAuth();
  const queryClient = useQueryClient();

  const [statusFilter, setStatusFilter] = useState("");
  const [page, setPage] = useState(1);
  const [selectedEvidenceId, setSelectedEvidenceId] = useState<string | null>(null);

  const obligationsQuery = useQuery({
    queryKey: ["obligations", "evidence-required"],
    queryFn: () => {
      const params = new URLSearchParams();
      params.set("page", "1");
      params.set("pageSize", "200");
      params.set("requiresEvidence", "true");
      return api.obligations(state?.token ?? "", params);
    },
    enabled: Boolean(state?.token),
  });

  const submissionsParams = useMemo(() => {
    const params = new URLSearchParams();
    params.set("page", String(page));
    params.set("pageSize", "10");
    if (statusFilter) {
      params.set("status", statusFilter);
    }
    return params;
  }, [page, statusFilter]);

  const submissionsQuery = useQuery({
    queryKey: ["evidence-submissions", page, statusFilter],
    queryFn: () => api.evidenceSubmissions(state?.token ?? "", submissionsParams),
    enabled: Boolean(state?.token),
  });

  const selectedHistoryQuery = useQuery({
    queryKey: ["evidence-history", selectedEvidenceId],
    queryFn: () => api.evidenceReviewHistory(state?.token ?? "", selectedEvidenceId ?? ""),
    enabled: Boolean(state?.token && selectedEvidenceId),
  });

  const form = useForm<SubmitEvidenceForm>({
    resolver: zodResolver(submitEvidenceSchema),
    defaultValues: {
      obligationId: "",
      notes: "",
      evidenceUri: "",
      fileName: "",
      mimeType: "application/pdf",
    },
  });

  const submitMutation = useMutation({
    mutationFn: (values: SubmitEvidenceForm) =>
      api.submitEvidence(state?.token ?? "", {
        obligationId: values.obligationId,
        notes: values.notes,
        evidenceUri: values.evidenceUri,
        fileName: values.fileName,
        mimeType: values.mimeType,
      }),
    onSuccess: async () => {
      form.reset({
        obligationId: "",
        notes: "",
        evidenceUri: "",
        fileName: "",
        mimeType: "application/pdf",
      });
      await queryClient.invalidateQueries({ queryKey: ["evidence-submissions"] });
      await queryClient.invalidateQueries({ queryKey: ["operations-dashboard"] });
    },
  });

  const pendingCount = submissionsQuery.data?.items.filter((item) => item.reviewStatus === "Pending").length ?? 0;

  return (
    <div className="space-y-5">
      <div>
        <p className="headline-kicker">Operations</p>
        <h1 className="display-title text-4xl leading-none text-slate-900">Evidence Register</h1>
        <p className="mt-1 text-sm text-slate-600">Submit completion evidence, track review decisions, and monitor remediation loops.</p>
      </div>

      <div className="grid gap-4 xl:grid-cols-3">
        <Card className="xl:col-span-1">
          <CardHeader>
            <CardTitle>Submit Evidence</CardTitle>
          </CardHeader>
          <CardContent>
            <form className="space-y-3" onSubmit={form.handleSubmit((values) => submitMutation.mutate(values))}>
              <div>
                <label className="mb-1 block text-xs uppercase tracking-wide text-muted-foreground">Obligation</label>
                <select
                  className="w-full rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900"
                  {...form.register("obligationId")}
                >
                  <option value="">Select obligation</option>
                  {obligationsQuery.data?.items.map((obligation) => (
                    <option key={obligation.id} value={obligation.id}>
                      {obligation.title}
                    </option>
                  ))}
                </select>
                {form.formState.errors.obligationId ? <p className="mt-1 text-xs text-rose-600">{form.formState.errors.obligationId.message}</p> : null}
              </div>

              <div>
                <label className="mb-1 block text-xs uppercase tracking-wide text-muted-foreground">Evidence URI</label>
                <Input placeholder="s3://contract-evidence/uptime-report-apr.pdf" {...form.register("evidenceUri")} />
                {form.formState.errors.evidenceUri ? <p className="mt-1 text-xs text-rose-600">{form.formState.errors.evidenceUri.message}</p> : null}
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="mb-1 block text-xs uppercase tracking-wide text-muted-foreground">File Name</label>
                  <Input placeholder="uptime-report-apr.pdf" {...form.register("fileName")} />
                </div>
                <div>
                  <label className="mb-1 block text-xs uppercase tracking-wide text-muted-foreground">MIME Type</label>
                  <Input placeholder="application/pdf" {...form.register("mimeType")} />
                </div>
              </div>

              <div>
                <label className="mb-1 block text-xs uppercase tracking-wide text-muted-foreground">Notes</label>
                <Textarea placeholder="Attach operational context for reviewers." {...form.register("notes")} />
                {form.formState.errors.notes ? <p className="mt-1 text-xs text-rose-600">{form.formState.errors.notes.message}</p> : null}
              </div>

              {submitMutation.isError ? <p className="text-xs text-rose-600">Submission failed. Check required fields.</p> : null}

              <Button type="submit" className="w-full" disabled={submitMutation.isPending}>
                {submitMutation.isPending ? "Submitting..." : "Submit Evidence"}
              </Button>
            </form>
          </CardContent>
        </Card>

        <Card className="xl:col-span-2">
          <CardHeader>
            <div className="flex flex-wrap items-center justify-between gap-3">
              <CardTitle>Evidence Submission Queue</CardTitle>
              <div className="flex items-center gap-2">
                <StatusPill value="Pending" />
                <span className="text-sm text-slate-600">{pendingCount} pending in current page</span>
              </div>
            </div>
          </CardHeader>
          <CardContent>
            <div className="mb-3 flex items-center justify-between gap-2">
              <select
                className="rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900"
                value={statusFilter}
                onChange={(event) => {
                  setPage(1);
                  setStatusFilter(event.target.value);
                }}
              >
                <option value="">All statuses</option>
                <option value="Pending">Pending</option>
                <option value="Approved">Approved</option>
                <option value="Rejected">Rejected</option>
              </select>
              <Button
                variant="secondary"
                onClick={() => {
                  setPage(1);
                  setStatusFilter("");
                }}
              >
                Clear Filter
              </Button>
            </div>

            {submissionsQuery.isLoading ? <p className="text-sm text-muted-foreground">Loading submissions...</p> : null}
            {submissionsQuery.isError ? <p className="text-sm text-rose-600">Failed to load submissions.</p> : null}

            {submissionsQuery.data?.items.length ? (
              <div className="space-y-2">
                {submissionsQuery.data.items.map((item) => (
                  <button
                    type="button"
                    key={item.id}
                    onClick={() => setSelectedEvidenceId(item.id)}
                    className="w-full rounded-lg border border-border/60 bg-slate-50 p-3 text-left transition hover:border-blue-200"
                  >
                    <div className="flex items-center justify-between gap-3">
                      <div>
                        <p className="text-sm font-medium text-slate-900">{item.obligationTitle}</p>
                        <p className="text-xs text-muted-foreground">{item.fileName} · {item.submittedBy}</p>
                      </div>
                      <StatusPill value={item.reviewStatus} />
                    </div>
                    <p className="mt-1 text-xs text-muted-foreground">Submitted {formatDate(item.submittedAt)} · {item.currentReviewer ?? "No reviewer assigned"}</p>
                  </button>
                ))}
              </div>
            ) : (
              !submissionsQuery.isLoading && <EmptyState title="No submissions" description="Evidence submissions matching this filter will appear here." />
            )}

            {submissionsQuery.data ? (
              <div className="mt-4 flex items-center justify-between text-sm text-slate-600">
                <p>
                  Page {submissionsQuery.data.page} of {submissionsQuery.data.totalPages}
                </p>
                <div className="space-x-2">
                  <Button variant="secondary" disabled={page <= 1} onClick={() => setPage((current) => current - 1)}>
                    Previous
                  </Button>
                  <Button
                    variant="secondary"
                    disabled={page >= submissionsQuery.data.totalPages}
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

      <Card>
        <CardHeader>
          <CardTitle>Review History</CardTitle>
        </CardHeader>
        <CardContent>
          {!selectedEvidenceId ? <p className="text-sm text-muted-foreground">Select a submission to inspect review history.</p> : null}
          {selectedHistoryQuery.isLoading ? <p className="text-sm text-muted-foreground">Loading review history...</p> : null}
          {selectedHistoryQuery.isError ? <p className="text-sm text-rose-600">Failed to load review history.</p> : null}

          <div className="space-y-2">
            {selectedHistoryQuery.data?.length ? (
              selectedHistoryQuery.data.map((review) => (
                <div key={review.id} className="rounded-lg border border-border/60 bg-slate-50 p-3">
                  <div className="flex items-center justify-between gap-3">
                    <p className="text-sm font-medium text-slate-900">{review.reviewerName}</p>
                    <StatusPill value={review.decision} />
                  </div>
                  <p className="mt-1 text-sm text-slate-600">{review.notes || "No notes"}</p>
                  {review.rejectionReason ? <p className="mt-1 text-xs text-rose-600">Reason: {review.rejectionReason}</p> : null}
                  <p className="mt-1 text-xs text-muted-foreground">{formatDate(review.reviewedAt)} · {humanizeEnum(review.decision)}</p>
                </div>
              ))
            ) : selectedEvidenceId && !selectedHistoryQuery.isLoading ? (
              <EmptyState title="No review actions yet" description="This submission has not been reviewed yet." />
            ) : null}
          </div>
        </CardContent>
      </Card>
    </div>
  );
}
