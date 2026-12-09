"use client";

import { useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { AuthGuard } from "@/components/workspace/auth-guard";
import { EmptyState } from "@/components/workspace/empty-state";
import { StatusPill } from "@/components/workspace/status-pill";
import { formatDate, formatMetadataText, humanizeEnum } from "@/lib/utils";
import { useAuth } from "@/lib/auth-context";
import { api } from "@/lib/api";

const RESOURCE_TYPES = ["", "Contract", "Obligation", "EvidenceSubmission", "ExceptionRequest", "RenewalRecord", "FeatureFlag", "User"];
const ACTION_TYPES = ["", "Create", "Update", "Delete", "StatusChange", "Approve", "Reject", "Assign", "Review", "Activate", "Login"];

// Read persisted audit events rather than inferring history from current record values.
export default function OversightAuditPage() {
  const { state } = useAuth();

  const [search, setSearch] = useState("");
  const [resourceType, setResourceType] = useState("");
  const [actionType, setActionType] = useState("");
  const [page, setPage] = useState(1);

  const params = useMemo(() => {
    const next = new URLSearchParams();
    next.set("page", String(page));
    next.set("pageSize", "20");
    if (search.trim()) {
      next.set("search", search.trim());
    }
    if (resourceType) {
      next.set("resourceType", resourceType);
    }
    if (actionType) {
      next.set("actionType", actionType);
    }
    return next;
  }, [page, search, resourceType, actionType]);

  const auditQuery = useQuery({
    queryKey: ["audit", page, search, resourceType, actionType],
    queryFn: () => api.auditLogs(state?.token ?? "", params),
    enabled: Boolean(state?.token),
  });

  return (
    <AuthGuard requiredPermission="audit.read">
      <div className="space-y-5">
      <div>
        <p className="headline-kicker">Management Console</p>
        <h1 className="display-title text-4xl leading-none text-slate-900">Audit Trail</h1>
        <p className="mt-1 text-sm text-slate-600">Who changed what and when across contracts, obligations, evidence, exceptions, and renewals.</p>
      </div>

      <Card>
        <CardHeader>
          <CardTitle>Filters</CardTitle>
        </CardHeader>
        <CardContent>
          <div className="grid gap-3 md:grid-cols-4">
            <Input value={search} onChange={(event) => { setPage(1); setSearch(event.target.value); }} placeholder="Search metadata / resource id" />

            <select className="rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900" value={resourceType} onChange={(event) => { setPage(1); setResourceType(event.target.value); }}>
              {RESOURCE_TYPES.map((item) => (
                <option key={item || "all-resource"} value={item}>{item || "All resources"}</option>
              ))}
            </select>

            <select className="rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900" value={actionType} onChange={(event) => { setPage(1); setActionType(event.target.value); }}>
              {ACTION_TYPES.map((item) => (
                <option key={item || "all-action"} value={item}>{item ? humanizeEnum(item) : "All actions"}</option>
              ))}
            </select>

            <Button
              variant="secondary"
              onClick={() => {
                setPage(1);
                setSearch("");
                setResourceType("");
                setActionType("");
              }}
            >
              Clear Filters
            </Button>
          </div>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle>Event Stream</CardTitle>
        </CardHeader>
        <CardContent>
          {auditQuery.isLoading ? <p className="text-sm text-muted-foreground">Loading audit logs...</p> : null}
          {auditQuery.isError ? <p className="text-sm text-rose-600">Failed to load audit logs.</p> : null}

          {auditQuery.data?.items.length ? (
            <div className="space-y-2">
              {auditQuery.data.items.map((item) => (
                <div key={item.id} className="rounded-lg border border-border/60 bg-slate-50 p-3">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <div className="flex items-center gap-2">
                      <StatusPill value={item.actionType} />
                      <p className="text-xs text-slate-600">{item.targetResourceType} · {item.targetResourceId.slice(0, 10)}</p>
                    </div>
                    <p className="text-xs text-muted-foreground">{formatDate(item.occurredAt)}</p>
                  </div>

                  <p className="mt-1 text-sm text-slate-900">{item.actorName ?? "System"}</p>
                  <p className="mt-1 text-sm leading-6 text-slate-700">{formatMetadataText(item.metadataJson)}</p>
                  <p className="mt-1 rounded-md border border-border/50 bg-slate-100/80 px-2 py-1 font-mono text-[11px] text-slate-500">{item.metadataJson}</p>
                  <p className="mt-1 text-[11px] text-muted-foreground">Correlation: {item.correlationId}</p>
                </div>
              ))}
            </div>
          ) : (
            !auditQuery.isLoading && <EmptyState title="No events found" description="Try broadening the audit filters." />
          )}

          {auditQuery.data ? (
            <div className="mt-4 flex items-center justify-between text-sm text-slate-600">
              <p>
                Page {auditQuery.data.page} of {auditQuery.data.totalPages}
              </p>
              <div className="space-x-2">
                <Button variant="secondary" disabled={page <= 1} onClick={() => setPage((current) => current - 1)}>
                  Previous
                </Button>
                <Button
                  variant="secondary"
                  disabled={page >= auditQuery.data.totalPages}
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
    </AuthGuard>
  );
}
