/**
 * Display helpers for dates. The API sends UTC ISO strings; these render them in the
 * viewer's own locale and timezone. Passing `undefined` as the locale is what tells
 * the browser to use its own setting.
 */
export function formatDateTime(iso: string): string {
  const date = new Date(iso);
  return date.toLocaleString(undefined, {
    dateStyle: "medium",
    timeStyle: "short"
  });
}

export function formatDate(iso: string): string {
  return new Date(iso).toLocaleDateString(undefined, { dateStyle: "medium" });
}

/** Converts an ISO timestamp into the local "YYYY-MM-DDTHH:mm" a datetime-local input expects. */
export function toDateTimeLocal(iso: string): string {
  const d = new Date(iso);
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

/**
 * Turns a deadline into a short human phrase plus an `overdue` flag the caller uses
 * to pick a colour — so the badge text and its styling can never disagree.
 */
export function relativeToNow(iso: string): { label: string; overdue: boolean } {
  const target = new Date(iso).getTime();
  const now = Date.now();
  const diffMs = target - now;
  const overdue = diffMs < 0;
  const days = Math.round(Math.abs(diffMs) / (1000 * 60 * 60 * 24));

  // Under an hour either way, "0 days" would read badly — use wording instead.
  if (Math.abs(diffMs) < 1000 * 60 * 60) {
    return { label: overdue ? "closed just now" : "due within the hour", overdue };
  }
  if (days === 0) {
    return { label: overdue ? "closed today" : "due today", overdue };
  }
  return { label: overdue ? `closed ${days}d ago` : `due in ${days}d`, overdue };
}
