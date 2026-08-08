"use client";

import Link from "next/link";
import { useState } from "react";
import { RoleGuard } from "@/components/RoleGuard";
import { DataTable, type Column } from "@/components/DataTable";
import { SubmissionStatusBadge } from "@/components/StatusBadge";
import { Badge, EmptyState, ErrorState, PageHeader, TableSkeleton } from "@/components/ui";
import { useQuery } from "@/hooks/useQuery";
import { api } from "@/lib/api";
import { formatDateTime } from "@/lib/format";
import type { PagedResult, SubmissionDto } from "@/types";

const PAGE_SIZE = 10;

export default function ResultsPage() {
  return (
    <RoleGuard allow={["Student"]}>
      <Content />
    </RoleGuard>
  );
}

function Content() {
  const [page, setPage] = useState(1);
  const query = useQuery(
    () => api.get<PagedResult<SubmissionDto>>("/api/submissions/mine", { page, pageSize: PAGE_SIZE }),
    [page]
  );

  const columns: Column<SubmissionDto>[] = [
    {
      header: "Assignment",
      cell: (s) => (
        <Link href={`/student/assignments/${s.assignmentId}`} className="font-medium text-brand-700 hover:underline">
          {s.assignmentTitle}
        </Link>
      )
    },
    { header: "Submitted", cell: (s) => formatDateTime(s.submittedAt) },
    { header: "Late", cell: (s) => (s.isLate ? <Badge tone="danger">Late</Badge> : <span className="text-slate-400">On time</span>) },
    { header: "Status", cell: (s) => <SubmissionStatusBadge status={s.status} /> },
    { header: "Marks", cell: (s) => (s.marks !== null ? `${s.marks} / ${s.maxMarks}` : "—") },
    { header: "Feedback", cell: (s) => s.feedback ?? "—" }
  ];

  return (
    <div>
      <PageHeader title="My results" description="Every submission you have made, with marks and feedback." />

      {query.loading ? (
        <TableSkeleton />
      ) : query.error ? (
        <ErrorState message={query.error} onRetry={query.reload} />
      ) : query.data && query.data.items.length > 0 ? (
        <DataTable
          columns={columns}
          rows={query.data.items}
          keyOf={(s) => s.id}
          page={page}
          pageSize={PAGE_SIZE}
          totalCount={query.data.totalCount}
          onPageChange={setPage}
        />
      ) : (
        <EmptyState title="No submissions yet" description="Once you submit an assignment it will show up here." />
      )}
    </div>
  );
}
