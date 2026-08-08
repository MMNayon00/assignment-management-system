"use client";

import { useState } from "react";
import { RoleGuard } from "@/components/RoleGuard";
import { DataTable, type Column } from "@/components/DataTable";
import { AssignmentStatusBadge, DeadlineBadge } from "@/components/StatusBadge";
import { EmptyState, ErrorState, PageHeader, TableSkeleton } from "@/components/ui";
import { selectClass, inputClass } from "@/components/FormField";
import { useQuery } from "@/hooks/useQuery";
import { api } from "@/lib/api";
import { formatDateTime } from "@/lib/format";
import type { AssignmentDto, ClassDto, PagedResult } from "@/types";

const PAGE_SIZE = 10;

export default function AdminAssignmentsPage() {
  return (
    <RoleGuard allow={["Admin"]}>
      <Content />
    </RoleGuard>
  );
}

function Content() {
  const [page, setPage] = useState(1);
  const [classId, setClassId] = useState("");
  const [status, setStatus] = useState("");
  const [search, setSearch] = useState("");

  const query = useQuery(
    () => api.get<PagedResult<AssignmentDto>>("/api/assignments", { page, pageSize: PAGE_SIZE, classId, status, search }),
    [page, classId, status, search]
  );
  const classesQuery = useQuery(() => api.get<PagedResult<ClassDto>>("/api/classes", { page: 1, pageSize: 100 }), []);
  const classes = classesQuery.data?.items ?? [];

  const columns: Column<AssignmentDto>[] = [
    { header: "Title", cell: (a) => <span className="font-medium text-slate-800">{a.title}</span> },
    { header: "Class", cell: (a) => a.className },
    { header: "Subject", cell: (a) => a.subjectName },
    { header: "Teacher", cell: (a) => a.createdByTeacherName },
    { header: "Status", cell: (a) => <AssignmentStatusBadge status={a.status} /> },
    { header: "Deadline", cell: (a) => <div className="flex flex-col gap-1"><span>{formatDateTime(a.deadline)}</span><DeadlineBadge deadline={a.deadline} /></div> },
    { header: "Submissions", cell: (a) => a.submissionCount }
  ];

  return (
    <div>
      <PageHeader title="All assignments" description="Read-only view across every class and teacher." />

      <div className="mb-4 flex flex-wrap gap-3">
        <input
          className={`${inputClass} max-w-xs`}
          placeholder="Search title"
          value={search}
          onChange={(e) => { setPage(1); setSearch(e.target.value); }}
        />
        <select className={`${selectClass} max-w-[12rem]`} value={classId} onChange={(e) => { setPage(1); setClassId(e.target.value); }}>
          <option value="">All classes</option>
          {classes.map((c) => (
            <option key={c.id} value={c.id}>{c.name}</option>
          ))}
        </select>
        <select className={`${selectClass} max-w-[10rem]`} value={status} onChange={(e) => { setPage(1); setStatus(e.target.value); }}>
          <option value="">All statuses</option>
          <option value="Draft">Draft</option>
          <option value="Published">Published</option>
        </select>
      </div>

      {query.loading ? (
        <TableSkeleton />
      ) : query.error ? (
        <ErrorState message={query.error} onRetry={query.reload} />
      ) : query.data && query.data.items.length > 0 ? (
        <DataTable
          columns={columns}
          rows={query.data.items}
          keyOf={(a) => a.id}
          page={page}
          pageSize={PAGE_SIZE}
          totalCount={query.data.totalCount}
          onPageChange={setPage}
        />
      ) : (
        <EmptyState title="No assignments found" description="Adjust the filters to see more." />
      )}
    </div>
  );
}
