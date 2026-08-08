"use client";

import { useState } from "react";
import { RoleGuard } from "@/components/RoleGuard";
import { DataTable, type Column } from "@/components/DataTable";
import { Modal, ConfirmDialog } from "@/components/Modal";
import { Button, EmptyState, ErrorState, PageHeader, TableSkeleton } from "@/components/ui";
import { FormField, selectClass } from "@/components/FormField";
import { useQuery } from "@/hooks/useQuery";
import { api, ApiError } from "@/lib/api";
import type { PagedResult, SubjectDto, TeacherAssignmentDto, UserDto } from "@/types";

const PAGE_SIZE = 10;

export default function TeacherAssignmentsPage() {
  return (
    <RoleGuard allow={["Admin"]}>
      <Content />
    </RoleGuard>
  );
}

function Content() {
  const [page, setPage] = useState(1);
  const [modalOpen, setModalOpen] = useState(false);
  const [teacherId, setTeacherId] = useState("");
  const [subjectId, setSubjectId] = useState("");
  const [formError, setFormError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [toDelete, setToDelete] = useState<TeacherAssignmentDto | null>(null);
  const [deleteError, setDeleteError] = useState<string | null>(null);

  const query = useQuery(
    () => api.get<PagedResult<TeacherAssignmentDto>>("/api/teacher-assignments", { page, pageSize: PAGE_SIZE }),
    [page]
  );
  const teachersQuery = useQuery(
    () => api.get<PagedResult<UserDto>>("/api/users", { page: 1, pageSize: 100, role: "Teacher" }),
    []
  );
  const subjectsQuery = useQuery(() => api.get<PagedResult<SubjectDto>>("/api/subjects", { page: 1, pageSize: 200 }), []);
  const teachers = teachersQuery.data?.items ?? [];
  const subjects = subjectsQuery.data?.items ?? [];

  const openCreate = () => {
    setTeacherId(teachers[0]?.id ?? "");
    setSubjectId(subjects[0]?.id ?? "");
    setFormError(null);
    setModalOpen(true);
  };

  const submit = async () => {
    const subject = subjects.find((s) => s.id === subjectId);
    if (!teacherId || !subject) {
      setFormError("Select a teacher and a subject.");
      return;
    }
    setSaving(true);
    setFormError(null);
    try {
      await api.post("/api/teacher-assignments", { teacherId, subjectId: subject.id, classId: subject.classId });
      setModalOpen(false);
      query.reload();
    } catch (err) {
      setFormError(err instanceof ApiError ? err.message : "Could not create the allocation.");
    } finally {
      setSaving(false);
    }
  };

  const confirmDelete = async () => {
    if (!toDelete) return;
    setDeleteError(null);
    try {
      await api.del(`/api/teacher-assignments/${toDelete.id}`);
      setToDelete(null);
      query.reload();
    } catch (err) {
      setDeleteError(err instanceof ApiError ? err.message : "Could not remove the allocation.");
    }
  };

  const columns: Column<TeacherAssignmentDto>[] = [
    { header: "Teacher", cell: (t) => <span className="font-medium text-slate-800">{t.teacherName}</span> },
    { header: "Subject", cell: (t) => t.subjectName },
    { header: "Class", cell: (t) => t.className },
    {
      header: "",
      className: "text-right",
      cell: (t) => (
        <Button variant="ghost" onClick={() => { setDeleteError(null); setToDelete(t); }}>
          Remove
        </Button>
      )
    }
  ];

  return (
    <div>
      <PageHeader
        title="Teacher allocations"
        description="Assign a teacher to teach a subject for a class. This drives what each teacher can manage."
        action={<Button onClick={openCreate}>New allocation</Button>}
      />

      {query.loading ? (
        <TableSkeleton />
      ) : query.error ? (
        <ErrorState message={query.error} onRetry={query.reload} />
      ) : query.data && query.data.items.length > 0 ? (
        <DataTable
          columns={columns}
          rows={query.data.items}
          keyOf={(t) => t.id}
          page={page}
          pageSize={PAGE_SIZE}
          totalCount={query.data.totalCount}
          onPageChange={setPage}
        />
      ) : (
        <EmptyState title="No allocations yet" description="Allocate a teacher to a subject and class." />
      )}

      <Modal
        open={modalOpen}
        title="New allocation"
        onClose={() => setModalOpen(false)}
        footer={
          <>
            <Button variant="secondary" onClick={() => setModalOpen(false)}>
              Cancel
            </Button>
            <Button onClick={submit} disabled={saving}>
              Create
            </Button>
          </>
        }
      >
        <div className="space-y-4">
          {formError && <div className="rounded-md bg-rose-50 px-3 py-2 text-sm text-rose-700">{formError}</div>}
          <FormField label="Teacher">
            <select className={selectClass} value={teacherId} onChange={(e) => setTeacherId(e.target.value)}>
              {teachers.map((t) => (
                <option key={t.id} value={t.id}>
                  {t.fullName}
                </option>
              ))}
            </select>
          </FormField>
          <FormField label="Subject (class)" hint="The class is taken from the subject.">
            <select className={selectClass} value={subjectId} onChange={(e) => setSubjectId(e.target.value)}>
              {subjects.map((s) => (
                <option key={s.id} value={s.id}>
                  {s.name} — {s.className}
                </option>
              ))}
            </select>
          </FormField>
        </div>
      </Modal>

      <ConfirmDialog
        open={!!toDelete}
        title="Remove allocation"
        message={deleteError ?? `Remove ${toDelete?.teacherName} from ${toDelete?.subjectName} (${toDelete?.className})?`}
        confirmLabel="Remove"
        onConfirm={confirmDelete}
        onCancel={() => setToDelete(null)}
      />
    </div>
  );
}
