"use client";

import { useMemo, useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { RoleGuard } from "@/components/RoleGuard";
import { DataTable, type Column } from "@/components/DataTable";
import { Modal } from "@/components/Modal";
import { Badge, Button, EmptyState, ErrorState, PageHeader, TableSkeleton } from "@/components/ui";
import { FormField, inputClass, selectClass } from "@/components/FormField";
import { useQuery } from "@/hooks/useQuery";
import { api, ApiError } from "@/lib/api";
import type { ClassDto, PagedResult, Role, UserDto } from "@/types";

const PAGE_SIZE = 10;

const schema = z
  .object({
    fullName: z.string().min(1, "Full name is required."),
    email: z.string().email("Enter a valid email."),
    role: z.enum(["Admin", "Teacher", "Student"]),
    password: z.string().optional(),
    classId: z.string().optional()
  })
  .refine((v) => v.role !== "Student" || (v.classId && v.classId.length > 0), {
    message: "Students must be assigned to a class.",
    path: ["classId"]
  });

type FormValues = z.infer<typeof schema>;

export default function UsersPage() {
  return (
    <RoleGuard allow={["Admin"]}>
      <UsersContent />
    </RoleGuard>
  );
}

function UsersContent() {
  const [page, setPage] = useState(1);
  const [roleFilter, setRoleFilter] = useState<string>("");
  const [search, setSearch] = useState("");
  const [editing, setEditing] = useState<UserDto | null>(null);
  const [modalOpen, setModalOpen] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  const usersQuery = useQuery(
    () => api.get<PagedResult<UserDto>>("/api/users", { page, pageSize: PAGE_SIZE, role: roleFilter, search }),
    [page, roleFilter, search]
  );
  const classesQuery = useQuery(() => api.get<PagedResult<ClassDto>>("/api/classes", { page: 1, pageSize: 100 }), []);
  const classes = classesQuery.data?.items ?? [];

  const {
    register,
    handleSubmit,
    reset,
    watch,
    formState: { errors, isSubmitting }
  } = useForm<FormValues>({ resolver: zodResolver(schema) });
  const selectedRole = watch("role");

  const openCreate = () => {
    setEditing(null);
    setFormError(null);
    reset({ fullName: "", email: "", role: "Student", password: "", classId: "" });
    setModalOpen(true);
  };

  const openEdit = (user: UserDto) => {
    setEditing(user);
    setFormError(null);
    reset({ fullName: user.fullName, email: user.email, role: user.role, password: "", classId: user.classId ?? "" });
    setModalOpen(true);
  };

  const onSubmit = handleSubmit(async (values) => {
    setFormError(null);
    const classId = values.role === "Student" ? values.classId || null : null;
    try {
      if (editing) {
        await api.put(`/api/users/${editing.id}`, { fullName: values.fullName, role: values.role, classId });
      } else {
        if (!values.password || values.password.length < 8) {
          setFormError("Password must be at least 8 characters.");
          return;
        }
        await api.post("/api/users", {
          fullName: values.fullName,
          email: values.email,
          password: values.password,
          role: values.role,
          classId
        });
      }
      setModalOpen(false);
      usersQuery.reload();
    } catch (err) {
      setFormError(err instanceof ApiError ? err.message : "Could not save the user.");
    }
  });

  const toggleActive = async (user: UserDto) => {
    await api.post(`/api/users/${user.id}/${user.isActive ? "deactivate" : "activate"}`);
    usersQuery.reload();
  };

  const columns = useMemo<Column<UserDto>[]>(
    () => [
      { header: "Name", cell: (u) => <span className="font-medium text-slate-800">{u.fullName}</span> },
      { header: "Email", cell: (u) => u.email },
      { header: "Role", cell: (u) => <Badge tone={u.role === "Admin" ? "info" : "neutral"}>{u.role}</Badge> },
      { header: "Class", cell: (u) => u.className ?? "—" },
      {
        header: "Status",
        cell: (u) => (u.isActive ? <Badge tone="success">Active</Badge> : <Badge tone="danger">Inactive</Badge>)
      },
      {
        header: "",
        className: "text-right",
        cell: (u) => (
          <div className="flex justify-end gap-2">
            <Button variant="secondary" onClick={() => openEdit(u)}>
              Edit
            </Button>
            <Button variant="ghost" onClick={() => toggleActive(u)}>
              {u.isActive ? "Deactivate" : "Activate"}
            </Button>
          </div>
        )
      }
    ],
    // eslint-disable-next-line react-hooks/exhaustive-deps
    []
  );

  return (
    <div>
      <PageHeader
        title="Users"
        description="Create and manage accounts. Deactivate instead of deleting to preserve history."
        action={<Button onClick={openCreate}>New user</Button>}
      />

      <div className="mb-4 flex flex-wrap gap-3">
        <input
          className={`${inputClass} max-w-xs`}
          placeholder="Search name or email"
          value={search}
          onChange={(e) => {
            setPage(1);
            setSearch(e.target.value);
          }}
        />
        <select
          className={`${selectClass} max-w-[10rem]`}
          value={roleFilter}
          onChange={(e) => {
            setPage(1);
            setRoleFilter(e.target.value);
          }}
        >
          <option value="">All roles</option>
          <option value="Admin">Admin</option>
          <option value="Teacher">Teacher</option>
          <option value="Student">Student</option>
        </select>
      </div>

      {usersQuery.loading ? (
        <TableSkeleton />
      ) : usersQuery.error ? (
        <ErrorState message={usersQuery.error} onRetry={usersQuery.reload} />
      ) : usersQuery.data && usersQuery.data.items.length > 0 ? (
        <DataTable
          columns={columns}
          rows={usersQuery.data.items}
          keyOf={(u) => u.id}
          page={page}
          pageSize={PAGE_SIZE}
          totalCount={usersQuery.data.totalCount}
          onPageChange={setPage}
        />
      ) : (
        <EmptyState title="No users found" description="Try adjusting the filters, or create a new user." />
      )}

      <Modal
        open={modalOpen}
        title={editing ? "Edit user" : "New user"}
        onClose={() => setModalOpen(false)}
        footer={
          <>
            <Button variant="secondary" onClick={() => setModalOpen(false)}>
              Cancel
            </Button>
            <Button onClick={onSubmit} disabled={isSubmitting}>
              {editing ? "Save changes" : "Create user"}
            </Button>
          </>
        }
      >
        <form onSubmit={onSubmit} className="space-y-4">
          {formError && <div className="rounded-md bg-rose-50 px-3 py-2 text-sm text-rose-700">{formError}</div>}
          <FormField label="Full name" error={errors.fullName?.message}>
            <input className={inputClass} {...register("fullName")} />
          </FormField>
          <FormField label="Email" error={errors.email?.message} hint={editing ? "Email cannot be changed." : undefined}>
            <input className={inputClass} type="email" disabled={!!editing} {...register("email")} />
          </FormField>
          {!editing && (
            <FormField label="Temporary password" error={errors.password?.message} hint="At least 8 characters.">
              <input className={inputClass} type="text" {...register("password")} />
            </FormField>
          )}
          <FormField label="Role" error={errors.role?.message}>
            <select className={selectClass} {...register("role")}>
              <option value="Student">Student</option>
              <option value="Teacher">Teacher</option>
              <option value="Admin">Admin</option>
            </select>
          </FormField>
          {selectedRole === "Student" && (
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
          )}
        </form>
      </Modal>
    </div>
  );
}
