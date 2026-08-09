"use client";

import Link from "next/link";
import { useState } from "react";
import { RoleGuard } from "@/components/RoleGuard";
import { DeadlineBadge, SubmissionStatusBadge } from "@/components/StatusBadge";
import { Badge, Card, EmptyState, ErrorState, PageHeader, Skeleton } from "@/components/ui";
import { useQuery } from "@/hooks/useQuery";
import { api } from "@/lib/api";
import { formatDateTime } from "@/lib/format";
import type { PagedResult, StudentAssignmentDto } from "@/types";

/**
 * The student's list of assignments, as cards.
 *
 * It calls /api/assignments/available, which is a different endpoint from the staff
 * list: the backend returns only published assignments for this student's own class,
 * each already annotated with that student's submission state.
 */
export default function StudentAssignmentsPage() {
  return (
    <RoleGuard allow={["Student"]}>
      <Content />
    </RoleGuard>
  );
}

function Content() {
  // No setter: a class rarely has more than 50 live assignments, so the page is fixed
  // at 1 and no pager is drawn. The state is kept so paging is easy to add later.
  const [page] = useState(1);
  const query = useQuery(
    () => api.get<PagedResult<StudentAssignmentDto>>("/api/assignments/available", { page, pageSize: 50 }),
    [page]
  );

  const items = query.data?.items ?? [];

  return (
    <div>
      <PageHeader title="Assignments" description="Published assignments for your class." />

      {query.loading ? (
        <div className="grid gap-3 sm:grid-cols-2">{[0, 1, 2, 3].map((i) => <Skeleton key={i} className="h-40" />)}</div>
      ) : query.error ? (
        <ErrorState message={query.error} onRetry={query.reload} />
      ) : items.length === 0 ? (
        <EmptyState title="Nothing to do yet" description="There are no published assignments for your class right now." />
      ) : (
        <div className="grid gap-3 sm:grid-cols-2">
          {items.map((a) => (
            <Link key={a.id} href={`/student/assignments/${a.id}`}>
              <Card className="flex h-full flex-col p-5 transition hover:border-brand-300 hover:shadow">
                <div className="flex items-start justify-between gap-2">
                  <h2 className="font-semibold text-slate-800">{a.title}</h2>
                  <DeadlineBadge deadline={a.deadline} />
                </div>
                <p className="mt-1 text-xs text-slate-400">{a.subjectName}</p>
                {/* line-clamp-3 truncates the preview so cards stay the same height in the grid. */}
                <p className="mt-3 line-clamp-3 flex-1 text-sm text-slate-600">{a.description}</p>
                <div className="mt-4 flex items-center justify-between text-sm">
                  <span className="text-slate-400">Due {formatDateTime(a.deadline)}</span>
                  <div className="flex items-center gap-2">
                    {/* Marks only exist once the work has been graded. */}
                    {a.marks !== null && <Badge tone="success">{a.marks} / {a.maxMarks}</Badge>}
                    {/* Passing null renders "Not submitted" — the reason the badge accepts null at all. */}
                    <SubmissionStatusBadge status={a.hasSubmitted ? a.submissionStatus : null} />
                  </div>
                </div>
              </Card>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}
