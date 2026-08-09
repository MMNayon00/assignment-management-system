"use client";

import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { RoleGuard } from "@/components/RoleGuard";
import { Button, Card, ErrorState, PageHeader, Skeleton } from "@/components/ui";
import { FormField, inputClass, selectClass, textareaClass } from "@/components/FormField";
import { useQuery } from "@/hooks/useQuery";
import { api, ApiError } from "@/lib/api";
import { useState } from "react";
import type { AssignmentDto, PagedResult, TeacherAssignmentDto } from "@/types";

// The create-assignment form.
//
// z.coerce.number() is needed because HTML inputs always yield strings — coerce
// converts before validating, so maxMarks arrives as a real number.
const schema = z.object({
  allocation: z.string().min(1, "Choose a class and subject."),
  title: z.string().min(1, "Title is required."),
  description: z.string().min(1, "Description is required."),
  deadline: z.string().min(1, "Deadline is required."),
  maxMarks: z.coerce.number().int().positive("Max marks must be greater than 0.").max(1000)
});
type FormValues = z.infer<typeof schema>;

/** Teacher-only page: the guard wraps the real content. */
export default function NewAssignmentPage() {
  return (
    <RoleGuard allow={["Teacher"]}>
      <Content />
    </RoleGuard>
  );
}

function Content() {
  const router = useRouter();
  const [serverError, setServerError] = useState<string | null>(null);
  // "mine" returns only this teacher's allocations, so the dropdown can only ever
  // offer class/subject pairs they are permitted to author for.
  const allocationsQuery = useQuery(
    () => api.get<PagedResult<TeacherAssignmentDto>>("/api/teacher-assignments/mine", { page: 1, pageSize: 100 }),
    []
  );
  const allocations = allocationsQuery.data?.items ?? [];

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting }
  } = useForm<FormValues>({ resolver: zodResolver(schema), defaultValues: { maxMarks: 100 } });

  // The form tracks one allocation id; the API wants classId and subjectId, so the
  // chosen allocation is looked up and unpacked here.
  const onSubmit = handleSubmit(async (values) => {
    setServerError(null);
    const allocation = allocations.find((a) => a.id === values.allocation);
    if (!allocation) {
      setServerError("Select a valid class and subject.");
      return;
    }
    try {
      await api.post<AssignmentDto>("/api/assignments", {
        title: values.title,
        description: values.description,
        // datetime-local gives a local-time string with no timezone. Converting to ISO
        // normalises it to UTC, which is what the backend stores and compares against.
        deadline: new Date(values.deadline).toISOString(),
        maxMarks: values.maxMarks,
        classId: allocation.classId,
        subjectId: allocation.subjectId
      });
      // Back to the list, where the new draft is waiting to be published.
      router.push("/teacher/assignments");
    } catch (err) {
      setServerError(err instanceof ApiError ? err.message : "Could not create the assignment.");
    }
  });

  return (
    <div>
      <PageHeader title="New assignment" description="Saved as a draft. Publish it when you are ready for students to see it." />

      {allocationsQuery.loading ? (
        <Skeleton className="h-96 max-w-2xl" />
      ) : allocationsQuery.error ? (
        <ErrorState message={allocationsQuery.error} onRetry={allocationsQuery.reload} />
      // A teacher with no allocations cannot create anything, so say why rather than
      // showing a form that would only fail on submit.
      ) : allocations.length === 0 ? (
        <ErrorState message="You have no class or subject allocations yet. Ask an admin to allocate you." />
      ) : (
        <Card className="max-w-2xl p-6">
          <form onSubmit={onSubmit} className="space-y-4">
            {serverError && <div className="rounded-md bg-rose-50 px-3 py-2 text-sm text-rose-700">{serverError}</div>}
            <FormField label="Class and subject" error={errors.allocation?.message}>
              <select className={selectClass} {...register("allocation")}>
                <option value="">Select…</option>
                {allocations.map((a) => (
                  <option key={a.id} value={a.id}>
                    {a.className} · {a.subjectName}
                  </option>
                ))}
              </select>
            </FormField>
            <FormField label="Title" error={errors.title?.message}>
              <input className={inputClass} {...register("title")} />
            </FormField>
            <FormField label="Description" error={errors.description?.message}>
              <textarea className={textareaClass} {...register("description")} />
            </FormField>
            <div className="grid gap-4 sm:grid-cols-2">
              <FormField label="Deadline" error={errors.deadline?.message} hint="Shown to students in their local time.">
                <input type="datetime-local" className={inputClass} {...register("deadline")} />
              </FormField>
              <FormField label="Max marks" error={errors.maxMarks?.message}>
                <input type="number" min={1} className={inputClass} {...register("maxMarks")} />
              </FormField>
            </div>
            <div className="flex justify-end gap-2 pt-2">
              <Button type="button" variant="secondary" onClick={() => router.push("/teacher/assignments")}>
                Cancel
              </Button>
              <Button type="submit" disabled={isSubmitting}>
                Create draft
              </Button>
            </div>
          </form>
        </Card>
      )}
    </div>
  );
}
