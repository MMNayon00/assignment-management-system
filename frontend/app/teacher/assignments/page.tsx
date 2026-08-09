"use client";

import Link from "next/link";
import { useState } from "react";
import { RoleGuard } from "@/components/RoleGuard";
import { DataTable, type Column } from "@/components/DataTable";
import { ConfirmDialog } from "@/components/Modal";
import { AssignmentStatusBadge, DeadlineBadge } from "@/components/StatusBadge";
import { Button, EmptyState, ErrorState, PageHeader, TableSkeleton } from "@/components/ui";
import { useQuery } from "@/hooks/useQuery";
import { api, ApiError } from "@/lib/api";
import { formatDateTime } from "@/lib/format";
import type { AssignmentDto, PagedResult } from "@/types";

// The teacher's home screen: the assignments they authored, with the actions that
// move each one through its lifecycle (publish, edit, delete) and a link into the
// grading list.
//
// It calls the same /api/assignments endpoint the admin page does — the backend
// narrows the results to this teacher's allocations, so no filter is needed here.
const PAGE_SIZE = 10;

/** Teacher-only page: the guard wraps the real content. */
export default function TeacherAssignmentsPage() {
  return (
    <RoleGuard allow={["Teacher"]}>
      <Content />
    </RoleGuard>
  );
}

function Content() {
  const [page, setPage] = useState(1);
  const [toDelete, setToDelete] = useState<AssignmentDto | null>(null);
  // One shared banner for publish and delete failures — both are row actions with no
  // form of their own to report into.
  const [actionError, setActionError] = useState<string | null>(null);

  const query = useQuery(
    () => api.get<PagedResult<AssignmentDto>>("/api/assignments", { page, pageSize: PAGE_SIZE }),
    [page]
  );

  // Draft -> Published, the point at which students can see it. One-way: there is no
  // unpublish, so the button only appears while the assignment is still a draft.
  const publish = async (a: AssignmentDto) => {
    setActionError(null);
    try {
      await api.post(`/api/assignments/${a.id}/publish`);
      query.reload();
    } catch (err) {
      setActionError(err instanceof ApiError ? err.message : "Could not publish.");
    }
  };

  // Expected to fail with a 409 once students have submitted; the message says so and
  // the dialog closes either way.
  const confirmDelete = async () => {
    if (!toDelete) return;
    setActionError(null);
    try {
      await api.del(`/api/assignments/${toDelete.id}`);
      setToDelete(null);
      query.reload();
    } catch (err) {
      setActionError(err instanceof ApiError ? err.message : "Could not delete.");
      setToDelete(null);
    }
  };

  // The title links straight to the grading list — the most common next step.
  const columns: Column<AssignmentDto>[] = [
    {
      header: "Title",
      cell: (a) => (
        <Link href={`/teacher/assignments/${a.id}/submissions`} className="font-medium text-brand-700 hover:underline">
          {a.title}
        </Link>
      )
    },
    { header: "Class / Subject", cell: (a) => `${a.className} · ${a.subjectName}` },
    { header: "Status", cell: (a) => <AssignmentStatusBadge status={a.status} /> },
    {
      header: "Deadline",
      cell: (a) => (
        <div className="flex flex-col gap-1">
          <span>{formatDateTime(a.deadline)}</span>
          <DeadlineBadge deadline={a.deadline} />
        </div>
      )
    },
    { header: "Submissions", cell: (a) => a.submissionCount },
    {
      header: "",
      className: "text-right",
      cell: (a) => (
        <div className="flex justify-end gap-2">
          {/* Publish is only offered for drafts. */}
          {a.status === "Draft" && (
            <Button variant="secondary" onClick={() => publish(a)}>
              Publish
            </Button>
          )}
          <Link href={`/teacher/assignments/${a.id}/edit`}>
            <Button variant="ghost">Edit</Button>
          </Link>
          <Button variant="ghost" onClick={() => setToDelete(a)}>
            Delete
          </Button>
        </div>
      )
    }
  ];

  return (
    <div>
      <PageHeader
        title="My assignments"
        description="Assignments for the classes and subjects you teach."
        action={
          <Link href="/teacher/assignments/new">
            <Button>New assignment</Button>
          </Link>
        }
      />

      {actionError && <div className="mb-4 rounded-md bg-rose-50 px-3 py-2 text-sm text-rose-700">{actionError}</div>}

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
        <EmptyState
          title="No assignments yet"
          description="Create your first assignment for a class and subject you teach."
          action={
            <Link href="/teacher/assignments/new">
              <Button>New assignment</Button>
            </Link>
          }
        />
      )}

      <ConfirmDialog
        open={!!toDelete}
        title="Delete assignment"
        message={`Delete "${toDelete?.title}"? Assignments with submissions cannot be deleted.`}
        confirmLabel="Delete"
        onConfirm={confirmDelete}
        onCancel={() => setToDelete(null)}
      />
    </div>
  );
}
