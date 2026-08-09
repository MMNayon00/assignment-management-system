"use client";

import { useEffect, useState } from "react";
import { RoleGuard } from "@/components/RoleGuard";
import { Button, Card, ErrorState, PageHeader, Skeleton } from "@/components/ui";
import { useQuery } from "@/hooks/useQuery";
import { api, ApiError } from "@/lib/api";
import type { AppSettingsDto } from "@/types";

/**
 * The admin settings screen. One toggle today, but the shape (load, edit locally,
 * save explicitly) is what any further settings would follow.
 */
export default function SettingsPage() {
  return (
    <RoleGuard allow={["Admin"]}>
      <Content />
    </RoleGuard>
  );
}

function Content() {
  const query = useQuery(() => api.get<AppSettingsDto>("/api/settings"), []);
  // Local copy of the setting. The checkbox edits this, and nothing is sent until
  // Save is pressed — so a mis-click is not immediately live for every student.
  const [allowEdit, setAllowEdit] = useState(false);
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Seeds the local copy once the fetch returns. Needed because useState only reads
  // its initial value on the first render, long before the data arrives.
  useEffect(() => {
    if (query.data) setAllowEdit(query.data.allowSubmissionEditBeforeDeadline);
  }, [query.data]);

  // Writes the toggle and reports success or failure inline next to the button.
  const save = async () => {
    setSaving(true);
    setMessage(null);
    setError(null);
    try {
      await api.put("/api/settings", { allowSubmissionEditBeforeDeadline: allowEdit });
      setMessage("Settings saved.");
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not save settings.");
    } finally {
      setSaving(false);
    }
  };

  return (
    <div>
      <PageHeader title="Settings" description="System-wide policy toggles." />

      {query.loading ? (
        <Skeleton className="h-40 max-w-xl" />
      ) : query.error ? (
        <ErrorState message={query.error} onRetry={query.reload} />
      ) : (
        <Card className="max-w-xl p-6">
          <label className="flex items-start gap-3">
            <input
              type="checkbox"
              className="mt-1 h-4 w-4 rounded border-slate-300 text-brand-600 focus:ring-brand-600"
              checked={allowEdit}
              onChange={(e) => setAllowEdit(e.target.checked)}
            />
            <span>
              <span className="block text-sm font-medium text-slate-800">Allow students to edit submissions before the deadline</span>
              <span className="mt-1 block text-sm text-slate-500">
                When off, submissions become read-only as soon as they are made (unless a teacher returns them for
                resubmission). When on, students may revise their answer up until the deadline passes.
              </span>
            </span>
          </label>

          <div className="mt-6 flex items-center gap-3">
            <Button onClick={save} disabled={saving}>
              {saving ? "Saving…" : "Save settings"}
            </Button>
            {message && <span className="text-sm text-emerald-600">{message}</span>}
            {error && <span className="text-sm text-rose-600">{error}</span>}
          </div>
        </Card>
      )}
    </div>
  );
}
