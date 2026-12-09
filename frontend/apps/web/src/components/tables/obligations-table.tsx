"use client";
// Render the obligation register with its status, owner and due-date context.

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
import type { ObligationListItem } from "@/lib/types";

const columnHelper = createColumnHelper<ObligationListItem>();

export function ObligationsTable({ items }: { items: ObligationListItem[] }) {
  const router = useRouter();

  const columns = useMemo(
    () => [
      columnHelper.accessor("title", {
        header: "Obligation",
        cell: (context) => <span className="font-medium text-slate-900">{context.getValue()}</span>,
      }),
      columnHelper.accessor("contractTitle", {
        header: "Contract",
      }),
      columnHelper.accessor("ownerName", {
        header: "Owner",
      }),
      columnHelper.accessor("category", {
        header: "Category",
      }),
      columnHelper.accessor("status", {
        header: "Status",
        cell: (context) => <StatusPill value={context.getValue()} />,
      }),
      columnHelper.accessor("dueDate", {
        header: "Due",
        cell: (context) => formatDate(context.getValue()),
      }),
      columnHelper.display({
        id: "flags",
        header: "Flags",
        cell: (context) => {
          const item = context.row.original;
          return (
            <div className="flex gap-2 text-xs">
              {item.requiresEvidence ? <StatusPill value="AwaitingEvidence" /> : null}
              {item.isBlocked ? <StatusPill value="AtRisk" /> : null}
            </div>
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
              onClick={() => router.push(`/operations/obligations/${row.original.id}`)}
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
