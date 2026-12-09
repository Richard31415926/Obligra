"use client";
// Render contract rows and table interactions without owning portfolio business rules.

import { useMemo } from "react";
import { useRouter } from "next/navigation";
import {
  createColumnHelper,
  flexRender,
  getCoreRowModel,
  useReactTable,
} from "@tanstack/react-table";
import { Table, Td, Th } from "@/components/ui/table";
import { StatusPill } from "@/components/workspace/status-pill";
import { formatDate } from "@/lib/utils";
import type { ContractListItem } from "@/lib/types";

const columnHelper = createColumnHelper<ContractListItem>();

export function ContractsTable({ items }: { items: ContractListItem[] }) {
  const router = useRouter();

  const columns = useMemo(
    () => [
      columnHelper.accessor("contractNumber", {
        header: "Contract #",
        cell: (context) => <span className="font-mono text-[11px] text-slate-500">{context.getValue()}</span>,
      }),
      columnHelper.accessor("title", {
        header: "Contract",
        cell: (context) => <span className="font-medium text-slate-900">{context.getValue()}</span>,
      }),
      columnHelper.accessor("counterpartyName", {
        header: "Counterparty",
      }),
      columnHelper.accessor("riskTier", {
        header: "Risk",
        cell: (context) => <StatusPill value={context.getValue()} />,
      }),
      columnHelper.accessor("status", {
        header: "Status",
        cell: (context) => <StatusPill value={context.getValue()} />,
      }),
      columnHelper.accessor("expirationDate", {
        header: "Expires",
        cell: (context) => formatDate(context.getValue()),
      }),
      columnHelper.display({
        id: "obligations",
        header: "Open / Overdue",
        cell: (context) => {
          const item = context.row.original;
          return (
            <span className="text-sm text-slate-600">
              {item.openObligations} / <span className="text-rose-600">{item.overdueObligations}</span>
            </span>
          );
        },
      }),
    ],
    [],
  );

  // TanStack Table intentionally returns functions that React Compiler cannot memoize.
  // eslint-disable-next-line react-hooks/incompatible-library
  const table = useReactTable({
    data: items,
    columns,
    getCoreRowModel: getCoreRowModel(),
  });

  return (
    <div className="overflow-hidden rounded-[26px] border border-border/70 bg-white">
      <Table>
        <thead className="bg-slate-100">
          {table.getHeaderGroups().map((headerGroup) => (
            <tr key={headerGroup.id}>
              {headerGroup.headers.map((header) => (
                <Th key={header.id}>
                  {header.isPlaceholder ? null : flexRender(header.column.columnDef.header, header.getContext())}
                </Th>
              ))}
            </tr>
          ))}
        </thead>

        <tbody>
          {table.getRowModel().rows.map((row) => (
            <tr
              key={row.id}
              className="cursor-pointer bg-transparent transition hover:bg-slate-50"
              onClick={() => router.push(`/operations/contracts/${row.original.id}`)}
            >
              {row.getVisibleCells().map((cell) => (
                <Td key={cell.id}>{flexRender(cell.column.columnDef.cell, cell.getContext())}</Td>
              ))}
            </tr>
          ))}
        </tbody>
      </Table>
    </div>
  );
}
