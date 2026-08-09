"use client";

import { useState } from "react";
import { useParams } from "next/navigation";
import { RoleGuard } from "@/components/RoleGuard";
import { Modal } from "@/components/Modal";
import { SubmissionStatusBadge } from "@/components/StatusBadge";
import { Badge, Button, Card, EmptyState, ErrorState, PageHeader, Skeleton } from "@/components/ui";
import { FormField, inputClass, textareaClass } from "@/components/FormField";
import { useQuery } from "@/hooks/useQuery";
import { api, ApiError } from "@/lib/api";
import { formatDateTime } from "@/lib/format";
import type { AssignmentDto, PagedResult, SubmissionDto } from "@/types";

/**
 * The grading screen: every student's submission for one assignment, each with a
 * panel for awarding marks or sending the work back.
 *
 * Cards rather than a table, because the answer text is the important content and
 * needs room to breathe.
 */
export default function SubmissionsPage() {
  return (
    <RoleGuard allow={["Teacher"]}>
      <Content />
    </RoleGuard>
  );
}

function Content() {
  const params = useParams<{ id: string }>();
  // The submission currently open in the grading panel; non-null is what opens it.
  const [grading, setGrading] = useState<SubmissionDto | null>(null);
  const [marks, setMarks] = useState("");
  const [feedback, setFeedback] = useState("");
  const [panelError, setPanelError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  // Two fetches: the assignment (for its title and MaxMarks, which bounds the input)
  // and the submissions themselves.
  const assignmentQuery = useQuery(() => api.get<AssignmentDto>(`/api/assignments/${params.id}`), [params.id]);
  const submissionsQuery = useQuery(
    () => api.get<PagedResult<SubmissionDto>>(`/api/assignments/${params.id}/submissions`, { page: 1, pageSize: 100 }),
    [params.id]
  );

  const assignment = assignmentQuery.data;

  // Pre-fills with any existing grade, so re-grading edits rather than starts over.
  const openGrade = (s: SubmissionDto) => {
    setGrading(s);
    setMarks(s.marks !== null ? String(s.marks) : "");
    setFeedback(s.feedback ?? "");
    setPanelError(null);
  };

  // Client-side bounds check for instant feedback. The backend enforces the same rule
  // — this copy is for the user's benefit, not for safety.
  const submitGrade = async () => {
    if (!grading || !assignment) return;
    const numeric = Number(marks);
    if (marks === "" || Number.isNaN(numeric)) {
      setPanelError("Enter a mark.");
      return;
    }
    if (numeric < 0 || numeric > assignment.maxMarks) {
      setPanelError(`Marks must be between 0 and ${assignment.maxMarks}.`);
      return;
    }
    setBusy(true);
    setPanelError(null);
    try {
      await api.patch(`/api/submissions/${grading.id}/grade`, { marks: numeric, feedback: feedback || null });
      setGrading(null);
      submissionsQuery.reload();
    } catch (err) {
      setPanelError(err instanceof ApiError ? err.message : "Could not save the grade.");
    } finally {
      setBusy(false);
    }
  };

  // The rework path: clears the grade and lets the student edit again, even after the
  // deadline. Note it hits the /status endpoint rather than /grade.
  const returnForResubmission = async () => {
    if (!grading) return;
    setBusy(true);
    setPanelError(null);
    try {
      await api.patch(`/api/submissions/${grading.id}/status`, { status: "ReturnedForResubmission" });
      setGrading(null);
      submissionsQuery.reload();
    } catch (err) {
      setPanelError(err instanceof ApiError ? err.message : "Could not return the submission.");
    } finally {
      setBusy(false);
    }
  };

  const submissions = submissionsQuery.data?.items ?? [];

  return (
    <div>
      <PageHeader
        title={assignment ? assignment.title : "Submissions"}
        description={assignment ? `${assignment.className} · ${assignment.subjectName} · out of ${assignment.maxMarks}` : undefined}
      />

      {submissionsQuery.loading || assignmentQuery.loading ? (
        <div className="space-y-3">{[0, 1, 2].map((i) => <Skeleton key={i} className="h-24" />)}</div>
      ) : submissionsQuery.error ? (
        <ErrorState message={submissionsQuery.error} onRetry={submissionsQuery.reload} />
      ) : submissions.length === 0 ? (
        <EmptyState title="No submissions yet" description="Students have not submitted anything for this assignment." />
      ) : (
        <div className="space-y-3">
          {submissions.map((s) => (
            <Card key={s.id} className="p-5">
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div className="min-w-0">
                  <div className="flex items-center gap-2">
                    <span className="font-medium text-slate-800">{s.studentName}</span>
                    <SubmissionStatusBadge status={s.status} />
                    {/* The late flag was decided at submission time and stored, so it cannot drift. */}
                    {s.isLate && <Badge tone="danger">Late</Badge>}
                  </div>
                  <p className="mt-1 text-xs text-slate-400">Submitted {formatDateTime(s.submittedAt)}</p>
                  {/* whitespace-pre-wrap preserves the line breaks the student typed. */}
                  <p className="mt-3 whitespace-pre-wrap text-sm text-slate-600">{s.answerText}</p>
                  {s.feedback && (
                    <p className="mt-3 rounded-md bg-slate-50 px-3 py-2 text-sm text-slate-600">
                      <span className="font-medium">Feedback:</span> {s.feedback}
                    </p>
                  )}
                </div>
                <div className="flex flex-col items-end gap-2">
                  <span className="text-sm text-slate-500">
                    {s.marks !== null ? `${s.marks} / ${s.maxMarks}` : "Ungraded"}
                  </span>
                  <Button variant="secondary" onClick={() => openGrade(s)}>
                    {s.status === "Graded" ? "Update grade" : "Grade"}
                  </Button>
                </div>
              </div>
            </Card>
          ))}
        </div>
      )}

      <Modal
        open={!!grading}
        title={grading ? `Grade ${grading.studentName}` : ""}
        onClose={() => setGrading(null)}
        footer={
          <>
            <Button variant="secondary" onClick={returnForResubmission} disabled={busy}>
              Return for resubmission
            </Button>
            <Button onClick={submitGrade} disabled={busy}>
              Save grade
            </Button>
          </>
        }
      >
        <div className="space-y-4">
          {panelError && <div className="rounded-md bg-rose-50 px-3 py-2 text-sm text-rose-700">{panelError}</div>}
          <FormField label={`Marks (0–${assignment?.maxMarks ?? 0})`}>
            <input
              type="number"
              min={0}
              max={assignment?.maxMarks}
              className={inputClass}
              value={marks}
              onChange={(e) => setMarks(e.target.value)}
            />
          </FormField>
          <FormField label="Feedback" hint="Optional, shared with the student.">
            <textarea className={textareaClass} value={feedback} onChange={(e) => setFeedback(e.target.value)} />
          </FormField>
        </div>
      </Modal>
    </div>
  );
}
