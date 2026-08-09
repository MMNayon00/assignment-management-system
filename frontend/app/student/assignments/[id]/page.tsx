"use client";

import { useEffect, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { RoleGuard } from "@/components/RoleGuard";
import { DeadlineBadge, SubmissionStatusBadge } from "@/components/StatusBadge";
import { Badge, Button, Card, ErrorState, PageHeader, Skeleton } from "@/components/ui";
import { FormField, textareaClass } from "@/components/FormField";
import { useQuery } from "@/hooks/useQuery";
import { api, ApiError } from "@/lib/api";
import { formatDateTime } from "@/lib/format";
import type { PagedResult, StudentAssignmentDto, SubmissionDto } from "@/types";

// The student's view of a single assignment, and the place they hand work in.
//
// This one page covers every state the work can be in — not yet submitted, submitted
// and locked, returned for rework, and graded — which is why so much of it is
// conditional rendering driven by the flags computed below.
const schema = z.object({ answerText: z.string().min(1, "Your answer cannot be empty.") });
type FormValues = z.infer<typeof schema>;

/** Student-only page: the guard wraps the real content. */
export default function StudentAssignmentDetailPage() {
  return (
    <RoleGuard allow={["Student"]}>
      <Content />
    </RoleGuard>
  );
}

function Content() {
  const params = useParams<{ id: string }>();
  const router = useRouter();
  const [serverError, setServerError] = useState<string | null>(null);

  const assignmentQuery = useQuery(
    () => api.get<StudentAssignmentDto>(`/api/assignments/available/${params.id}`),
    [params.id]
  );
  // There is no "get my submission for assignment X" endpoint, so the student's own
  // submissions are fetched and the matching one is picked out below.
  const mineQuery = useQuery(
    () => api.get<PagedResult<SubmissionDto>>("/api/submissions/mine", { page: 1, pageSize: 100 }),
    [params.id]
  );

  const assignment = assignmentQuery.data;
  const submission = mineQuery.data?.items.find((s) => s.assignmentId === params.id) ?? null;

  // The state machine behind the whole page:
  //   canSubmit - nothing handed in yet, so show an empty form
  //   canEdit   - either the teacher returned it (allowed even past the deadline),
  //               or it is still ungraded and the deadline has not passed
  // The default of `true` in the deadline check is deliberate: if the assignment has
  // not loaded, assume closed rather than offering an edit that would be rejected.
  //
  // This mirrors the server rules but cannot fully reproduce them — the admin
  // edit-before-deadline toggle is not visible to students, so a permitted-looking
  // edit may still come back refused. The banner handles that case.
  const isGraded = submission?.status === "Graded";
  const isReturned = submission?.status === "ReturnedForResubmission";
  const canSubmit = !submission;
  const canEdit = !!submission && (isReturned || (!isGraded && !(assignment?.isPastDeadline ?? true)));

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting }
  } = useForm<FormValues>({ resolver: zodResolver(schema) });

  // Pre-fill the textarea with the existing answer once it loads, so an edit starts from it.
  useEffect(() => {
    reset({ answerText: submission?.answerText ?? "" });
  }, [submission, reset]);

  // First submission POSTs to the assignment; a revision PUTs to the submission.
  // Two different endpoints, one form.
  const onSubmit = handleSubmit(async (values) => {
    setServerError(null);
    try {
      if (submission) {
        await api.put(`/api/submissions/${submission.id}`, { answerText: values.answerText, fileUrl: null });
      } else {
        await api.post(`/api/assignments/${params.id}/submissions`, { answerText: values.answerText, fileUrl: null });
      }
      router.push("/student/results");
    } catch (err) {
      setServerError(err instanceof ApiError ? err.message : "Could not save your submission.");
    }
  });

  const loading = assignmentQuery.loading || mineQuery.loading;

  return (
    <div>
      <PageHeader title={assignment?.title ?? "Assignment"} description={assignment ? assignment.subjectName : undefined} />

      {loading ? (
        <Skeleton className="h-96 max-w-2xl" />
      ) : assignmentQuery.error ? (
        <ErrorState message={assignmentQuery.error} onRetry={assignmentQuery.reload} />
      ) : assignment ? (
        <div className="max-w-2xl space-y-4">
          <Card className="p-6">
            <div className="flex flex-wrap items-center gap-2">
              <DeadlineBadge deadline={assignment.deadline} />
              <SubmissionStatusBadge status={submission?.status ?? null} />
              {submission?.isLate && <Badge tone="danger">Late</Badge>}
              <span className="text-sm text-slate-400">Due {formatDateTime(assignment.deadline)} · out of {assignment.maxMarks}</span>
            </div>
            <p className="mt-4 whitespace-pre-wrap text-sm text-slate-600">{assignment.description}</p>
          </Card>

          {/* The result card, once a teacher has awarded marks. */}
          {isGraded && submission && (
            <Card className="p-6">
              <h2 className="text-sm font-semibold text-slate-700">Your result</h2>
              <p className="mt-2 text-2xl font-semibold text-slate-900">
                {submission.marks} <span className="text-base font-normal text-slate-400">/ {submission.maxMarks}</span>
              </p>
              {submission.feedback && (
                <p className="mt-3 rounded-md bg-slate-50 px-3 py-2 text-sm text-slate-600">{submission.feedback}</p>
              )}
            </Card>
          )}

          {/* The form, shown only while the student is actually allowed to write. */}
          {(canSubmit || canEdit) && (
            <Card className="p-6">
              <h2 className="mb-3 text-sm font-semibold text-slate-700">
                {canSubmit ? "Submit your answer" : "Edit your answer"}
              </h2>
              {/* Explains why an edit is possible even though the deadline may have passed. */}
              {isReturned && (
                <p className="mb-3 rounded-md bg-amber-50 px-3 py-2 text-sm text-amber-800">
                  Your teacher returned this for resubmission. You may revise and submit it once more.
                </p>
              )}
              <form onSubmit={onSubmit} className="space-y-4">
                {serverError && <div className="rounded-md bg-rose-50 px-3 py-2 text-sm text-rose-700">{serverError}</div>}
                <FormField label="Answer" error={errors.answerText?.message}>
                  <textarea className={textareaClass} {...register("answerText")} />
                </FormField>
                <div className="flex justify-end">
                  <Button type="submit" disabled={isSubmitting}>
                    {canSubmit ? "Submit" : "Save changes"}
                  </Button>
                </div>
              </form>
            </Card>
          )}

          {/* Submitted but locked and not yet graded: show the answer read-only. */}
          {submission && !canEdit && !isGraded && (
            <Card className="p-6">
              <h2 className="text-sm font-semibold text-slate-700">Your submission</h2>
              <p className="mt-2 whitespace-pre-wrap text-sm text-slate-600">{submission.answerText}</p>
              <p className="mt-3 text-xs text-slate-400">
                Editing is closed for this submission.
              </p>
            </Card>
          )}
        </div>
      ) : null}
    </div>
  );
}
