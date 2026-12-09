"use client";

import { useEffect, useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Input } from "@/components/ui/input";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { ObligationsTable } from "@/components/tables/obligations-table";
import { FilterChip } from "@/components/workspace/filter-chip";
import { EmptyState } from "@/components/workspace/empty-state";
import { useAuth } from "@/lib/auth-context";
import { api } from "@/lib/api";

// Keep obligation filters separate from the data returned for the current server page.
export default function OperationsObligationsPage() {
  const { state } = useAuth();
  const [searchInput, setSearchInput] = useState("");
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState("");
  const [category, setCategory] = useState("");
  const [requiresEvidence, setRequiresEvidence] = useState("");
  const [sortBy, setSortBy] = useState("dueDate");
  const [sortDirection, setSortDirection] = useState("asc");
  const [page, setPage] = useState(1);

  useEffect(() => {
    const handle = window.setTimeout(() => setSearch(searchInput), 300);
    return () => window.clearTimeout(handle);
  }, [searchInput]);

  const params = useMemo(() => {
    const next = new URLSearchParams();
    next.set("page", String(page));
    next.set("pageSize", "14");
    next.set("sortBy", sortBy);
    next.set("sortDirection", sortDirection);
    if (search) next.set("search", search);
    if (status) next.set("status", status);
    if (category) next.set("category", category);
    if (requiresEvidence) next.set("requiresEvidence", requiresEvidence);
    return next;
  }, [page, search, status, category, requiresEvidence, sortBy, sortDirection]);

  const obligationsQuery = useQuery({
    queryKey: ["obligations", page, search, status, category, requiresEvidence, sortBy, sortDirection],
    queryFn: () => api.obligations(state?.token ?? "", params),
    enabled: Boolean(state?.token),
  });

  const hasFilters = Boolean(search || status || category || requiresEvidence);

  return (
    <div className="space-y-4">
      <div>
        <p className="headline-kicker">Operations</p>
        <h1 className="display-title text-4xl leading-none text-slate-900">Obligation Queue</h1>
      </div>

      <Card>
        <CardHeader>
          <CardTitle>Filters and Sorting</CardTitle>
        </CardHeader>
        <CardContent>
          <div className="grid gap-3 md:grid-cols-2 lg:grid-cols-6">
            <Input
              value={searchInput}
              onChange={(event) => {
                setPage(1);
                setSearchInput(event.target.value);
              }}
              placeholder="Search obligations, contracts"
              className="lg:col-span-2"
            />

            <select
              value={status}
              onChange={(event) => {
                setPage(1);
                setStatus(event.target.value);
              }}
              className="rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900"
            >
              <option value="">All statuses</option>
              <option value="Active">Active</option>
              <option value="InProgress">In Progress</option>
              <option value="UnderReview">Under Review</option>
              <option value="AtRisk">At Risk</option>
              <option value="Overdue">Overdue</option>
              <option value="Satisfied">Satisfied</option>
            </select>

            <select
              value={category}
              onChange={(event) => {
                setPage(1);
                setCategory(event.target.value);
              }}
              className="rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900"
            >
              <option value="">All categories</option>
              <option value="Sla">SLA</option>
              <option value="Reporting">Reporting</option>
              <option value="Payment">Payment</option>
              <option value="Certification">Certification</option>
              <option value="Insurance">Insurance</option>
              <option value="Governance">Governance</option>
              <option value="ServiceLevel">Service Level</option>
            </select>

            <select value={requiresEvidence} onChange={(event) => { setPage(1); setRequiresEvidence(event.target.value); }} className="rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900">
              <option value="">Evidence: Any</option>
              <option value="true">Evidence required</option>
              <option value="false">No evidence required</option>
            </select>

            <div className="grid grid-cols-2 gap-2">
              <select value={sortBy} onChange={(event) => setSortBy(event.target.value)} className="rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900">
                <option value="dueDate">Due date</option>
                <option value="status">Status</option>
                <option value="title">Title</option>
                <option value="updatedAt">Updated</option>
              </select>
              <select value={sortDirection} onChange={(event) => setSortDirection(event.target.value)} className="rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900">
                <option value="asc">Asc</option>
                <option value="desc">Desc</option>
              </select>
            </div>
          </div>

          <div className="mt-3 flex flex-wrap items-center gap-2">
            {search ? <FilterChip label="Search" value={search} onClear={() => { setSearch(""); setSearchInput(""); setPage(1); }} /> : null}
            {status ? <FilterChip label="Status" value={status} onClear={() => { setStatus(""); setPage(1); }} /> : null}
            {category ? <FilterChip label="Category" value={category} onClear={() => { setCategory(""); setPage(1); }} /> : null}
            {requiresEvidence ? <FilterChip label="Evidence" value={requiresEvidence === "true" ? "Required" : "Not required"} onClear={() => { setRequiresEvidence(""); setPage(1); }} /> : null}
            {hasFilters ? (
              <Button
                variant="ghost"
                onClick={() => {
                  setSearch("");
                  setSearchInput("");
                  setStatus("");
                  setCategory("");
                  setRequiresEvidence("");
                  setSortBy("dueDate");
                  setSortDirection("asc");
                  setPage(1);
                }}
              >
                Reset All
              </Button>
            ) : null}
          </div>
        </CardContent>
      </Card>

      {obligationsQuery.isLoading ? <p className="text-sm text-muted-foreground">Loading obligations...</p> : null}
      {obligationsQuery.isError ? <p className="text-sm text-rose-600">Failed to load obligations.</p> : null}

      {obligationsQuery.data?.items.length ? <ObligationsTable items={obligationsQuery.data.items} /> : null}
      {obligationsQuery.data && obligationsQuery.data.items.length === 0 ? <EmptyState title="No obligations found" description="No obligations match the current filters." /> : null}

      {obligationsQuery.data ? (
        <div className="flex items-center justify-between text-sm text-slate-600">
          <p>
            Page {obligationsQuery.data.page} of {obligationsQuery.data.totalPages} ({obligationsQuery.data.totalCount} total)
          </p>
          <div className="space-x-2">
            <Button variant="secondary" disabled={page <= 1} onClick={() => setPage((current) => current - 1)}>
              Previous
            </Button>
            <Button
              variant="secondary"
              disabled={page >= obligationsQuery.data.totalPages}
              onClick={() => setPage((current) => current + 1)}
            >
              Next
            </Button>
          </div>
        </div>
      ) : null}
    </div>
  );
}
