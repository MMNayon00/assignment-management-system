import { Badge } from "@/components/ui";
import { relativeToNow } from "@/lib/format";
import type { AssignmentStatus, SubmissionStatus } from "@/types";

export function AssignmentStatusBadge({ status }: { status: AssignmentStatus }) {
  return status === "Published" ? <Badge tone="success">Published</Badge> : <Badge tone="neutral">Draft</Badge>;
}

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

export function DeadlineBadge({ deadline }: { deadline: string }) {
  const { label, overdue } = relativeToNow(deadline);
  return <Badge tone={overdue ? "danger" : "info"}>{overdue ? `Closed · ${label}` : label}</Badge>;
}
