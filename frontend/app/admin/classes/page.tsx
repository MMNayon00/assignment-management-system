"use client";

import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { RoleGuard } from "@/components/RoleGuard";
import { DataTable, type Column } from "@/components/DataTable";
import { Modal, ConfirmDialog } from "@/components/Modal";
import { Button, EmptyState, ErrorState, PageHeader, TableSkeleton } from "@/components/ui";
import { FormField, inputClass } from "@/components/FormField";
import { useQuery } from "@/hooks/useQuery";
import { api, ApiError } from "@/lib/api";
import type { ClassDto, PagedResult } from "@/types";

// Admin CRUD for classes. Same structure as app/admin/users/page.tsx (which carries
// the fuller explanation of the pattern), plus a delete flow.
const PAGE_SIZE = 10;
const schema = z.object({
  name: z.string().min(1, "Name is required."),
  code: z.string().min(1, "Code is required.")
});
type FormValues = z.infer<typeof schema>;

/** Admin-only page: the guard wraps the real content. */
export default function ClassesPage() {
  return (
    <RoleGuard allow={["Admin"]}>
      <ClassesContent />
    </RoleGuard>
  );
}

function ClassesContent() {
  const [page, setPage] = useState(1);
  const [editing, setEditing] = useState<ClassDto | null>(null);
  const [modalOpen, setModalOpen] = useState(false);
  // The row awaiting delete confirmation — non-null is what opens the confirm dialog.
  const [toDelete, setToDelete] = useState<ClassDto | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  // Kept separate from formError so a failed delete does not surface inside the edit
  // form. The likely failure here is a deliberate 409: the class still has subjects
  // or students, and that message is worth showing verbatim.
  const [deleteError, setDeleteError] = useState<string | null>(null);

  const query = useQuery(
    () => api.get<PagedResult<ClassDto>>("/api/classes", { page, pageSize: PAGE_SIZE }),
    [page]
  );

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting }
  } = useForm<FormValues>({ resolver: zodResolver(schema) });

  const openCreate = () => {
    setEditing(null);
    setFormError(null);
    reset({ name: "", code: "" });
    setModalOpen(true);
  };
  const openEdit = (c: ClassDto) => {
    setEditing(c);
    setFormError(null);
    reset({ name: c.name, code: c.code });
    setModalOpen(true);
  };

  // PUT when editing an existing class, POST when creating a new one.
  const onSubmit = handleSubmit(async (values) => {
    setFormError(null);
    try {
      if (editing) await api.put(`/api/classes/${editing.id}`, values);
      else await api.post("/api/classes", values);
      setModalOpen(false);
      query.reload();
    } catch (err) {
      setFormError(err instanceof ApiError ? err.message : "Could not save the class.");
    }
  });

  // Runs only after the user confirms. The API refuses (409) if the class is still in
  // use, and that message is shown rather than swallowed.
  const confirmDelete = async () => {
    if (!toDelete) return;
    setDeleteError(null);
    try {
      await api.del(`/api/classes/${toDelete.id}`);
      setToDelete(null);
      query.reload();
    } catch (err) {
      setDeleteError(err instanceof ApiError ? err.message : "Could not delete the class.");
    }
  };

  // The table columns; the counts come pre-computed from the API.
  const columns: Column<ClassDto>[] = [
    { header: "Name", cell: (c) => <span className="font-medium text-slate-800">{c.name}</span> },
    { header: "Code", cell: (c) => c.code },
    { header: "Subjects", cell: (c) => c.subjectCount },
    { header: "Students", cell: (c) => c.studentCount },
    {
      header: "",
      className: "text-right",
      cell: (c) => (
        <div className="flex justify-end gap-2">
          <Button variant="secondary" onClick={() => openEdit(c)}>
            Edit
          </Button>
          <Button variant="ghost" onClick={() => { setDeleteError(null); setToDelete(c); }}>
            Delete
          </Button>
        </div>
      )
    }
  ];

  return (
    <div>
      <PageHeader title="Classes" description="Groups students are enrolled in." action={<Button onClick={openCreate}>New class</Button>} />

      {query.loading ? (
        <TableSkeleton />
      ) : query.error ? (
        <ErrorState message={query.error} onRetry={query.reload} />
      ) : query.data && query.data.items.length > 0 ? (
        <DataTable
          columns={columns}
          rows={query.data.items}
          keyOf={(c) => c.id}
          page={page}
          pageSize={PAGE_SIZE}
          totalCount={query.data.totalCount}
          onPageChange={setPage}
        />
      ) : (
        <EmptyState title="No classes yet" description="Create your first class to get started." />
      )}

      <Modal
        open={modalOpen}
        title={editing ? "Edit class" : "New class"}
        onClose={() => setModalOpen(false)}
        footer={
          <>
            <Button variant="secondary" onClick={() => setModalOpen(false)}>
              Cancel
            </Button>
            <Button onClick={onSubmit} disabled={isSubmitting}>
              {editing ? "Save" : "Create"}
            </Button>
          </>
        }
      >
        <form onSubmit={onSubmit} className="space-y-4">
          {formError && <div className="rounded-md bg-rose-50 px-3 py-2 text-sm text-rose-700">{formError}</div>}
          <FormField label="Name" error={errors.name?.message}>
            <input className={inputClass} {...register("name")} />
          </FormField>
          <FormField label="Code" error={errors.code?.message} hint="Short unique code, e.g. G9.">
            <input className={inputClass} {...register("code")} />
          </FormField>
        </form>
      </Modal>

      {/* Guard rail on the destructive action — no delete happens on a single stray click. */}
      <ConfirmDialog
        open={!!toDelete}
        title="Delete class"
        message={deleteError ?? `Delete "${toDelete?.name}"? This cannot be undone.`}
        confirmLabel="Delete"
        onConfirm={confirmDelete}
        onCancel={() => setToDelete(null)}
      />
    </div>
  );
}
