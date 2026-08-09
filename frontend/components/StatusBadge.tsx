import { Badge } from "@/components/ui";
import { relativeToNow } from "@/lib/format";
import type { AssignmentStatus, SubmissionStatus } from "@/types";

// Maps each domain status onto a Badge tone. Centralised here so "Graded" is green
// on every screen and the vocabulary cannot drift between pages.
export function AssignmentStatusBadge({ status }: { status: AssignmentStatus }) {
  return status === "Published" ? <Badge tone="success">Published</Badge> : <Badge tone="neutral">Draft</Badge>;
}

// null means the student has not handed anything in — a state worth showing, not hiding.
export function SubmissionStatusBadge({ status }: { status: SubmissionStatus | null }) {
  if (!status) return <Badge tone="warning">Not submitted</Badge>;
  switch (status) {
    case "Graded":
      return <Badge tone="success">Graded</Badge>;
    case "ReturnedForResubmission":
      return <Badge tone="warning">Returned</Badge>;
    default:
      return <Badge tone="info">Submitted</Badge>;
  }
}

/** Turns a raw deadline into "due in 3d" / "closed 2d ago", coloured to match. */
export function DeadlineBadge({ deadline }: { deadline: string }) {
  const { label, overdue } = relativeToNow(deadline);
  return <Badge tone={overdue ? "danger" : "info"}>{overdue ? `Closed · ${label}` : label}</Badge>;
}
