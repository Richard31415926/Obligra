"use client";

import { useEffect, useMemo, useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { Input } from "@/components/ui/input";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { ContractsTable } from "@/components/tables/contracts-table";
import { FilterChip } from "@/components/workspace/filter-chip";
import { EmptyState } from "@/components/workspace/empty-state";
import { useAuth } from "@/lib/auth-context";
import { api } from "@/lib/api";
import { downloadCsvFile } from "@/lib/utils";

// Drive the contract table from server results rather than filtering a client-side sample.
export default function OperationsContractsPage() {
  const { state } = useAuth();
  const [searchInput, setSearchInput] = useState("");
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState("");
  const [riskTier, setRiskTier] = useState("");
  const [sortBy, setSortBy] = useState("updatedAt");
  const [sortDirection, setSortDirection] = useState("desc");
  const [page, setPage] = useState(1);

  useEffect(() => {
    // Separate keystrokes from the effective search so rapid typing does not immediately request every intermediate value.
    const handle = window.setTimeout(() => setSearch(searchInput), 300);
    return () => window.clearTimeout(handle);
  }, [searchInput]);

  const params = useMemo(() => {
    const next = new URLSearchParams();
    next.set("page", String(page));
    next.set("pageSize", "12");
    next.set("sortBy", sortBy);
    next.set("sortDirection", sortDirection);
    if (search) next.set("search", search);
    if (status) next.set("status", status);
    if (riskTier) next.set("riskTier", riskTier);
    return next;
  }, [page, search, status, riskTier, sortBy, sortDirection]);

  const contractsQuery = useQuery({
    // Use all effective filters, sort options and the page in the cache key.
    queryKey: ["contracts", page, search, status, riskTier, sortBy, sortDirection],
    queryFn: () => api.contracts(state?.token ?? "", params),
    enabled: Boolean(state?.token),
  });

  const exportMutation = useMutation({
    mutationFn: () => {
      // Reuse the current portfolio filters when asking the API for the CSV export.
      const exportParams = new URLSearchParams(params);
      exportParams.set("page", "1");
      exportParams.set("pageSize", "5000");
      return api.exportContracts(state?.token ?? "", exportParams);
    },
    onSuccess: (csv) => {
      downloadCsvFile("obligra-contracts-export.csv", csv);
    },
  });

  const hasFilters = Boolean(search || status || riskTier);

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <p className="headline-kicker">Operations</p>
          <h1 className="display-title text-4xl leading-none text-slate-900">Contract Portfolio</h1>
        </div>

        <Button variant="secondary" onClick={() => exportMutation.mutate()} disabled={exportMutation.isPending}>
          {exportMutation.isPending ? "Exporting..." : "Export CSV"}
        </Button>
      </div>

      <Card>
        <CardHeader>
          <CardTitle>Filters and Sorting</CardTitle>
        </CardHeader>
        <CardContent>
          <div className="grid gap-3 md:grid-cols-3 lg:grid-cols-6">
            <Input
              value={searchInput}
              onChange={(event) => {
                setPage(1);
                setSearchInput(event.target.value);
              }}
              placeholder="Search title, counterparty, contract #"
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
              <option value="Draft">Draft</option>
              <option value="PendingApproval">Pending Approval</option>
              <option value="Expired">Expired</option>
            </select>

            <select
              value={riskTier}
              onChange={(event) => {
                setPage(1);
                setRiskTier(event.target.value);
              }}
              className="rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900"
            >
              <option value="">All risk tiers</option>
              <option value="Low">Low</option>
              <option value="Medium">Medium</option>
              <option value="High">High</option>
              <option value="Critical">Critical</option>
            </select>

            <select value={sortBy} onChange={(event) => setSortBy(event.target.value)} className="rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900">
              <option value="updatedAt">Last updated</option>
              <option value="title">Title</option>
              <option value="expirationDate">Expiration date</option>
              <option value="riskTier">Risk tier</option>
            </select>

            <select value={sortDirection} onChange={(event) => setSortDirection(event.target.value)} className="rounded-lg border border-border bg-white px-3.5 py-2.5 text-sm text-slate-900">
              <option value="desc">Descending</option>
              <option value="asc">Ascending</option>
            </select>
          </div>

          <div className="mt-3 flex flex-wrap items-center gap-2">
            {search ? <FilterChip label="Search" value={search} onClear={() => { setSearch(""); setSearchInput(""); setPage(1); }} /> : null}
            {status ? <FilterChip label="Status" value={status} onClear={() => { setStatus(""); setPage(1); }} /> : null}
            {riskTier ? <FilterChip label="Risk" value={riskTier} onClear={() => { setRiskTier(""); setPage(1); }} /> : null}
            {hasFilters ? (
              <Button
                variant="ghost"
                onClick={() => {
                  setSearch("");
                  setSearchInput("");
                  setStatus("");
                  setRiskTier("");
                  setSortBy("updatedAt");
                  setSortDirection("desc");
                  setPage(1);
                }}
              >
                Reset All
              </Button>
            ) : null}
          </div>
        </CardContent>
      </Card>

      {contractsQuery.isLoading ? <p className="text-sm text-muted-foreground">Loading contracts...</p> : null}
      {contractsQuery.isError ? <p className="text-sm text-rose-600">Failed to load contracts.</p> : null}

      {contractsQuery.data?.items.length ? <ContractsTable items={contractsQuery.data.items} /> : null}
      {contractsQuery.data && contractsQuery.data.items.length === 0 ? <EmptyState title="No contracts found" description="Try broadening filters or search terms." /> : null}

      {contractsQuery.data ? (
        <div className="flex items-center justify-between text-sm text-slate-600">
          <p>
            Page {contractsQuery.data.page} of {contractsQuery.data.totalPages} ({contractsQuery.data.totalCount} total)
          </p>
          <div className="space-x-2">
            <Button variant="secondary" disabled={page <= 1} onClick={() => setPage((current) => current - 1)}>
              Previous
            </Button>
            <Button
              variant="secondary"
              disabled={page >= contractsQuery.data.totalPages}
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
