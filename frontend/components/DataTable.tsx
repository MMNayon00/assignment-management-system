"use client";

import type { ReactNode } from "react";
import { Button } from "@/components/ui";

/**
 * A column definition. `cell` is a function rather than a field name, so a column can
 * render anything — a badge, a button, joined fields — while staying type-safe
 * against the row type.
 */
export interface Column<T> {
  header: string;
  cell: (row: T) => ReactNode;
  className?: string;
}

interface DataTableProps<T> {
  columns: Column<T>[];
  rows: T[];
  keyOf: (row: T) => string;
  page: number;
  pageSize: number;
  totalCount: number;
  onPageChange: (page: number) => void;
}

/**
 * Generic table with a pager, shared by every list screen.
 *
 * Deliberately stateless: it holds no data and does no fetching. The parent owns the
 * current page and reacts to onPageChange, which keeps paging in step with whatever
 * filters that page also applies.
 */
export function DataTable<T>({ columns, rows, keyOf, page, pageSize, totalCount, onPageChange }: DataTableProps<T>) {
  // Always at least 1, so an empty table reads "Page 1 / 1" rather than "1 / 0".
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
  // The "11-20 of 57" range shown bottom-left.
  const from = totalCount === 0 ? 0 : (page - 1) * pageSize + 1;
  const to = Math.min(page * pageSize, totalCount);

  return (
    <div className="overflow-hidden rounded-xl border border-slate-200 bg-white">
      <div className="overflow-x-auto">
        <table className="min-w-full divide-y divide-slate-200 text-sm">
          <thead className="bg-slate-50">
            <tr>
              {columns.map((col) => (
                <th key={col.header} className={`px-4 py-3 text-left font-semibold text-slate-600 ${col.className ?? ""}`}>
                  {col.header}
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {rows.map((row) => (
              <tr key={keyOf(row)} className="hover:bg-slate-50">
                {columns.map((col) => (
                  <td key={col.header} className={`px-4 py-3 text-slate-700 ${col.className ?? ""}`}>
                    {col.cell(row)}
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <div className="flex items-center justify-between border-t border-slate-200 px-4 py-3 text-sm text-slate-500">
        <span>
          {from}–{to} of {totalCount}
        </span>
        <div className="flex items-center gap-2">
          <Button variant="secondary" onClick={() => onPageChange(page - 1)} disabled={page <= 1}>
            Previous
          </Button>
          <span className="tabular-nums">
            Page {page} / {totalPages}
          </span>
          <Button variant="secondary" onClick={() => onPageChange(page + 1)} disabled={page >= totalPages}>
            Next
          </Button>
        </div>
      </div>
    </div>
  );
}
