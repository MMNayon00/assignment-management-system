"use client";

import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { RoleGuard } from "@/components/RoleGuard";
import { DataTable, type Column } from "@/components/DataTable";
import { Modal, ConfirmDialog } from "@/components/Modal";
import { Button, EmptyState, ErrorState, PageHeader, TableSkeleton } from "@/components/ui";
import { FormField, inputClass, selectClass } from "@/components/FormField";
import { useQuery } from "@/hooks/useQuery";
import { api, ApiError } from "@/lib/api";
import type { ClassDto, PagedResult, SubjectDto } from "@/types";

// Admin CRUD for subjects. Same shape as the classes page, with one addition: a
// subject must belong to a class, so there is a class dropdown in the form and a
// class filter above the table.
const PAGE_SIZE = 10;
// classId is required here, unlike on the users form where it depends on the role.
const schema = z.object({
  name: z.string().min(1, "Name is required."),
  code: z.string().min(1, "Code is required."),
  classId: z.string().min(1, "Choose a class.")
});
type FormValues = z.infer<typeof schema>;

/** Admin-only page: the guard wraps the real content. */
export default function SubjectsPage() {
  return (
    <RoleGuard allow={["Admin"]}>
      <SubjectsContent />
    </RoleGuard>
  );
}

function SubjectsContent() {
  const [page, setPage] = useState(1);
  // Narrows the table to one class; empty string means "all".
  const [classFilter, setClassFilter] = useState("");
  const [editing, setEditing] = useState<SubjectDto | null>(null);
  const [modalOpen, setModalOpen] = useState(false);
  const [toDelete, setToDelete] = useState<SubjectDto | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const [deleteError, setDeleteError] = useState<string | null>(null);

  const query = useQuery(
    () => api.get<PagedResult<SubjectDto>>("/api/subjects", { page, pageSize: PAGE_SIZE, classId: classFilter }),
    [page, classFilter]
  );
  // Feeds both the filter dropdown and the class picker in the form.
  const classesQuery = useQuery(() => api.get<PagedResult<ClassDto>>("/api/classes", { page: 1, pageSize: 100 }), []);
  const classes = classesQuery.data?.items ?? [];

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting }
  } = useForm<FormValues>({ resolver: zodResolver(schema) });

  const openCreate = () => {
    setEditing(null);
    setFormError(null);
    reset({ name: "", code: "", classId: classes[0]?.id ?? "" });
    setModalOpen(true);
  };
  const openEdit = (s: SubjectDto) => {
    setEditing(s);
    setFormError(null);
    reset({ name: s.name, code: s.code, classId: s.classId });
    setModalOpen(true);
  };

  const onSubmit = handleSubmit(async (values) => {
    setFormError(null);
    try {
      if (editing) await api.put(`/api/subjects/${editing.id}`, values);
      else await api.post("/api/subjects", values);
      setModalOpen(false);
      query.reload();
    } catch (err) {
      setFormError(err instanceof ApiError ? err.message : "Could not save the subject.");
    }
  });

  // The API refuses (409) if any assignment or teacher allocation still references
  // this subject.
  const confirmDelete = async () => {
    if (!toDelete) return;
    setDeleteError(null);
    try {
      await api.del(`/api/subjects/${toDelete.id}`);
      setToDelete(null);
      query.reload();
    } catch (err) {
      setDeleteError(err instanceof ApiError ? err.message : "Could not delete the subject.");
    }
  };

  const columns: Column<SubjectDto>[] = [
    { header: "Name", cell: (s) => <span className="font-medium text-slate-800">{s.name}</span> },
    { header: "Code", cell: (s) => s.code },
    { header: "Class", cell: (s) => s.className },
    {
      header: "",
      className: "text-right",
      cell: (s) => (
        <div className="flex justify-end gap-2">
          <Button variant="secondary" onClick={() => openEdit(s)}>
            Edit
          </Button>
          <Button variant="ghost" onClick={() => { setDeleteError(null); setToDelete(s); }}>
            Delete
          </Button>
        </div>
      )
    }
  ];

  return (
    <div>
      <PageHeader
        title="Subjects"
        description="Subjects are scoped to a single class."
        action={<Button onClick={openCreate}>New subject</Button>}
      />

      <div className="mb-4">
        <select
          className={`${selectClass} max-w-xs`}
          value={classFilter}
          onChange={(e) => {
            setPage(1);
            setClassFilter(e.target.value);
          }}
        >
          <option value="">All classes</option>
          {classes.map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
            </option>
          ))}
        </select>
      </div>

      {query.loading ? (
        <TableSkeleton />
      ) : query.error ? (
        <ErrorState message={query.error} onRetry={query.reload} />
      ) : query.data && query.data.items.length > 0 ? (
        <DataTable
          columns={columns}
          rows={query.data.items}
          keyOf={(s) => s.id}
          page={page}
          pageSize={PAGE_SIZE}
          totalCount={query.data.totalCount}
          onPageChange={setPage}
        />
      ) : (
        <EmptyState title="No subjects yet" description="Create a subject and assign it to a class." />
      )}

      <Modal
        open={modalOpen}
        title={editing ? "Edit subject" : "New subject"}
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
          <FormField label="Code" error={errors.code?.message}>
            <input className={inputClass} {...register("code")} />
          </FormField>
          <FormField label="Class" error={errors.classId?.message}>
            <select className={selectClass} {...register("classId")}>
              <option value="">Select a class</option>
              {classes.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name} ({c.code})
                </option>
              ))}
            </select>
          </FormField>
        </form>
      </Modal>

      <ConfirmDialog
        open={!!toDelete}
        title="Delete subject"
        message={deleteError ?? `Delete "${toDelete?.name}"?`}
        confirmLabel="Delete"
        onConfirm={confirmDelete}
        onCancel={() => setToDelete(null)}
      />
    </div>
  );
}
