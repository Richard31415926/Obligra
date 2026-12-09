"use client";

import Link from "next/link";
import { useParams } from "next/navigation";
import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { AlertTriangle, ArrowRight, Clock3, FileStack, ShieldAlert, UserCircle2 } from "lucide-react";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { StatusPill } from "@/components/workspace/status-pill";
import { EmptyState } from "@/components/workspace/empty-state";
import { formatCurrency, formatDate, formatMetadataText } from "@/lib/utils";
import { useAuth } from "@/lib/auth-context";
import { api } from "@/lib/api";

const blockClass = "rounded-xl border border-border bg-slate-50 p-4";

// Use one contract detail record to present versions, obligations and renewal context together.
export default function ContractDetailPage() {
  const params = useParams<{ id: string }>();
  const { state, hasPermission } = useAuth();
  const queryClient = useQueryClient();
  const [approvalNotes, setApprovalNotes] = useState("All required metadata and obligation mappings reviewed.");

  const contractQuery = useQuery({
    queryKey: ["contract", params.id],
    queryFn: () => api.contract(state?.token ?? "", params.id),
    enabled: Boolean(state?.token && params.id),
  });

  const activationMutation = useMutation({
    mutationFn: () => api.activateContract(state?.token ?? "", params.id, approvalNotes),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["contract", params.id] });
      await queryClient.invalidateQueries({ queryKey: ["contracts"] });
      await queryClient.invalidateQueries({ queryKey: ["audit"] });
    },
  });

  if (contractQuery.isLoading) {
    return <p className="text-sm text-muted-foreground">Loading contract detail...</p>;
  }

  if (contractQuery.isError || !contractQuery.data) {
    return <p className="text-sm text-rose-600">Contract detail could not be loaded.</p>;
  }

  const contract = contractQuery.data;
  const noticeDeadline = new Date(contract.expirationDate);
  noticeDeadline.setDate(noticeDeadline.getDate() - contract.noticePeriodDays);

  return (
    <div className="space-y-4">
      <section className="workspace-hero top-rule overflow-hidden">
        <div className="flex flex-wrap items-start justify-between gap-4 border-b border-border pb-5">
          <div>
            <p className="headline-kicker">Contract Detail</p>
            <div className="mt-2 flex flex-wrap items-center gap-2">
              <h1 className="display-title text-[2rem] text-slate-900">{contract.title}</h1>
              <StatusPill value={contract.status} />
              <StatusPill value={contract.riskTier} />
            </div>
            <p className="mt-3 text-sm text-slate-600">
              {contract.contractNumber} · {contract.contractType} · {contract.governingRegion}
            </p>
            <p className="mt-3 max-w-4xl text-sm leading-7 text-slate-600">{contract.summary}</p>
          </div>
          <div className="rounded-xl border border-slate-200 bg-slate-50 px-4 py-4 text-sm text-slate-700">
            <p className="section-label">Counterparty</p>
            <p className="mt-2 font-medium text-slate-900">{contract.counterpartyName}</p>
            <p className="mt-2 text-xs text-slate-500">Owner: {contract.ownerName}</p>
            <p className="mt-1 text-xs text-slate-500">Notice deadline: {formatDate(noticeDeadline.toISOString())}</p>
          </div>
        </div>

        <div className="mt-5 grid gap-4 md:grid-cols-3">
          <div className={blockClass}>
            <div className="flex items-start justify-between gap-3">
              <div>
                <p className="section-label">Counterparty</p>
                <p className="mt-2 text-sm font-medium text-slate-900">{contract.counterpartyName}</p>
                <p className="mt-2 text-xs text-slate-500">Effective {formatDate(contract.effectiveDate)}</p>
              </div>
              <div className="rounded-lg bg-blue-50 p-2 text-blue-700">
                <ShieldAlert className="h-4 w-4" />
              </div>
            </div>
          </div>

          <div className={blockClass}>
            <div className="flex items-start justify-between gap-3">
              <div>
                <p className="section-label">Operational owner</p>
                <p className="mt-2 text-sm font-medium text-slate-900">{contract.ownerName}</p>
                <p className="mt-2 text-xs text-slate-500">Renewal terms maintained as structured metadata.</p>
              </div>
              <div className="rounded-lg bg-slate-200 p-2 text-slate-700">
                <UserCircle2 className="h-4 w-4" />
              </div>
            </div>
          </div>

          <div className={blockClass}>
            <div className="flex items-start justify-between gap-3">
              <div>
                <p className="section-label">Notice deadline</p>
                <p className="mt-2 text-sm font-medium text-slate-900">{formatDate(noticeDeadline.toISOString())}</p>
                <p className="mt-2 text-xs text-slate-500">{contract.noticePeriodDays} days before expiration.</p>
              </div>
              <div className="rounded-lg bg-amber-50 p-2 text-amber-700">
                <Clock3 className="h-4 w-4" />
              </div>
            </div>
          </div>
        </div>
      </section>

      <div className="grid gap-4 xl:grid-cols-3">
        <Card className="xl:col-span-2">
          <CardHeader>
            <CardTitle>Contract Summary</CardTitle>
          </CardHeader>
          <CardContent className="space-y-4 text-sm">
            <div className="grid gap-4 md:grid-cols-2">
              <div className={blockClass}>
                <p className="section-label">Effective date</p>
                <p className="mt-2 text-sm font-medium text-slate-900">{formatDate(contract.effectiveDate)}</p>
              </div>
              <div className={blockClass}>
                <p className="section-label">Expiration date</p>
                <p className="mt-2 text-sm font-medium text-slate-900">{formatDate(contract.expirationDate)}</p>
              </div>
              <div className={blockClass}>
                <p className="section-label">Contract type</p>
                <p className="mt-2 text-sm font-medium text-slate-900">{contract.contractType}</p>
              </div>
              <div className={blockClass}>
                <p className="section-label">Governing region</p>
                <p className="mt-2 text-sm font-medium text-slate-900">{contract.governingRegion}</p>
              </div>
              <div className={`${blockClass} md:col-span-2`}>
                <p className="section-label">Renewal Terms</p>
                <p className="mt-2 text-sm leading-7 text-slate-600">{contract.renewalTerms}</p>
                <div className="mt-3 grid gap-3 md:grid-cols-2">
                  <p className="text-xs text-slate-500">Auto-renew: {contract.autoRenew ? "Yes" : "No"}</p>
                  <p className="text-xs text-slate-500">Notice period: {contract.noticePeriodDays} days</p>
                </div>
                {contract.renewalRiskNotes ? <p className="mt-3 text-sm text-amber-700">{contract.renewalRiskNotes}</p> : null}
              </div>
            </div>

            <div className="rounded-xl border border-border bg-white px-4 py-4">
              <p className="section-label">Tags</p>
              <div className="mt-3 flex flex-wrap gap-2">
                {contract.tags.map((tag) => (
                  <span
                    key={`${tag.category}-${tag.name}`}
                    className="rounded-full border px-3 py-1 text-[11px] font-medium uppercase tracking-[0.08em]"
                    style={{ borderColor: tag.colorHex, color: tag.colorHex }}
                  >
                    {tag.category}: {tag.name}
                  </span>
                ))}
              </div>
            </div>
          </CardContent>
        </Card>

        <div className="space-y-4">
          {contract.status === "PendingApproval" && hasPermission("contracts.activate") ? (
            <Card>
              <CardHeader>
                <CardTitle>Activation Control</CardTitle>
              </CardHeader>
              <CardContent className="space-y-3">
                <div className="rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm leading-7 text-amber-800">
                  Activating this contract will promote linked obligations from draft into live operational tracking.
                </div>
                <Textarea
                  value={approvalNotes}
                  onChange={(event) => setApprovalNotes(event.target.value)}
                  placeholder="Approval notes recorded in audit history"
                />
                {activationMutation.isError ? <p className="text-xs text-rose-600">Contract activation failed.</p> : null}
                <Button onClick={() => activationMutation.mutate()} disabled={activationMutation.isPending}>
                  {activationMutation.isPending ? "Activating..." : "Activate Contract"}
                </Button>
              </CardContent>
            </Card>
          ) : null}

          <Card>
            <CardHeader>
              <CardTitle>Breach / Service Credit Exposure</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3">
              {contract.serviceCreditEvents.length === 0 ? (
                <EmptyState title="No service credit events" description="No breach or credit exposure has been recorded for this contract." />
              ) : (
                contract.serviceCreditEvents.map((event) => (
                  <div key={event.id} className={blockClass}>
                    <div className="flex items-center justify-between gap-3">
                      <StatusPill value={event.severity} />
                      <p className="text-sm font-semibold text-rose-700">{formatCurrency(event.amount)}</p>
                    </div>
                    <p className="mt-3 text-sm leading-7 text-slate-600">{event.description}</p>
                    <p className="mt-3 text-xs text-slate-500">
                      {formatDate(event.eventDate)} · Exposure: {event.isBreachExposure ? "Yes" : "No"}
                    </p>
                  </div>
                ))
              )}
            </CardContent>
          </Card>
        </div>
      </div>

      <div className="grid gap-4 xl:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle>Linked Obligations</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            {contract.obligations.length ? (
              contract.obligations.map((obligation) => (
                <div key={obligation.id} className={blockClass}>
                  <div className="flex items-center justify-between gap-3">
                    <Link
                      href={`/operations/obligations/${obligation.id}`}
                      className="inline-flex items-center gap-2 text-sm font-medium text-slate-900 underline-offset-4 hover:text-blue-700 hover:underline"
                    >
                      {obligation.title}
                      <ArrowRight className="h-3.5 w-3.5" />
                    </Link>
                    <StatusPill value={obligation.status} />
                  </div>
                  <p className="mt-3 text-xs text-slate-500">Owner: {obligation.ownerName} · Due {formatDate(obligation.dueDate)}</p>
                </div>
              ))
            ) : (
              <EmptyState title="No obligations linked" description="This contract does not currently have structured obligations." />
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>Timeline</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            {contract.timeline.length ? (
              contract.timeline.map((item, index) => (
                <div key={`${item.timestamp}-${index}`} className={blockClass}>
                  <div className="flex items-center justify-between gap-3">
                    <p className="section-label">{item.type}</p>
                    <p className="text-xs text-slate-500">{formatDate(item.timestamp)}</p>
                  </div>
                  <p className="mt-2 text-sm font-medium text-slate-900">{item.actorName}</p>
                  <p className="mt-2 text-sm leading-7 text-slate-600">{formatMetadataText(item.description)}</p>
                </div>
              ))
            ) : (
              <EmptyState title="No timeline events" description="Contract lifecycle events will appear here." />
            )}
          </CardContent>
        </Card>
      </div>

      <div className="grid gap-4 xl:grid-cols-2">
        <Card>
          <CardHeader>
            <div className="flex items-center justify-between gap-3">
              <CardTitle>Document Register</CardTitle>
              <FileStack className="h-4 w-4 text-slate-500" />
            </div>
          </CardHeader>
          <CardContent className="space-y-3">
            {contract.documents.length ? (
              contract.documents.map((document) => (
                <div key={document.id} className={blockClass}>
                  <p className="text-sm font-medium text-slate-900">{document.fileName}</p>
                  <p className="mt-2 text-xs text-slate-500">
                    {document.documentType} · {document.mimeType} · {formatDate(document.uploadedAt)}
                  </p>
                </div>
              ))
            ) : (
              <EmptyState title="No linked documents" description="Contract documents and exhibit files will appear here." />
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>Version History</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            {contract.versions.length ? (
              contract.versions.map((version) => (
                <div key={version.versionNumber} className={blockClass}>
                  <div className="flex items-center justify-between gap-3">
                    <p className="text-sm font-medium text-slate-900">Version {version.versionNumber}</p>
                    {version.isCurrent ? <StatusPill value="Active" /> : null}
                  </div>
                  <p className="mt-2 text-sm leading-7 text-slate-600">{version.changeSummary}</p>
                  <p className="mt-2 text-xs text-slate-500">{formatDate(version.createdAt)}</p>
                </div>
              ))
            ) : (
              <EmptyState title="No version history" description="Contract versions will appear here once revisions are recorded." />
            )}
          </CardContent>
        </Card>
      </div>

      {contract.serviceCreditEvents.some((event) => event.isBreachExposure) ? (
        <div className="rounded-xl border border-rose-200 bg-rose-50 px-5 py-4 text-sm leading-7 text-rose-700">
          <AlertTriangle className="mr-2 inline h-4 w-4" />
          This contract currently has recorded breach exposure. Review linked service credit events and overdue obligations.
        </div>
      ) : null}
    </div>
  );
}
