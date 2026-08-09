"use client";

import { useEffect, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { RoleGuard } from "@/components/RoleGuard";
import { Button, Card, ErrorState, PageHeader, Skeleton } from "@/components/ui";
import { FormField, inputClass, textareaClass } from "@/components/FormField";
import { useQuery } from "@/hooks/useQuery";
import { api, ApiError } from "@/lib/api";
import { toDateTimeLocal } from "@/lib/format";
import type { AssignmentDto } from "@/types";

// Editing an existing assignment. Same fields as the create form minus the
// allocation: class and subject are fixed once an assignment exists, because moving
// it would orphan any submissions already made against it.
const schema = z.object({
  title: z.string().min(1, "Title is required."),
  description: z.string().min(1, "Description is required."),
  deadline: z.string().min(1, "Deadline is required."),
  maxMarks: z.coerce.number().int().positive("Max marks must be greater than 0.").max(1000)
});
type FormValues = z.infer<typeof schema>;

/** Teacher-only page: the guard wraps the real content. */
export default function EditAssignmentPage() {
  return (
    <RoleGuard allow={["Teacher"]}>
      <Content />
    </RoleGuard>
  );
}

function Content() {
  // The [id] segment of the URL — this file lives at /teacher/assignments/[id]/edit.
  const params = useParams<{ id: string }>();
  const router = useRouter();
  const [serverError, setServerError] = useState<string | null>(null);

  const query = useQuery(() => api.get<AssignmentDto>(`/api/assignments/${params.id}`), [params.id]);

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting }
  } = useForm<FormValues>({ resolver: zodResolver(schema) });

  // Pre-fills the form once the assignment loads. reset() is the right tool here
  // rather than defaultValues, which React only reads on the first render — before
  // the fetch has returned.
  useEffect(() => {
    if (query.data) {
      reset({
        title: query.data.title,
        description: query.data.description,
        // The API sends UTC ISO; a datetime-local input needs local "YYYY-MM-DDTHH:mm".
        // The onSubmit below converts it back.
        deadline: toDateTimeLocal(query.data.deadline),
        maxMarks: query.data.maxMarks
      });
    }
  }, [query.data, reset]);

  const onSubmit = handleSubmit(async (values) => {
    setServerError(null);
    try {
      await api.put(`/api/assignments/${params.id}`, {
        title: values.title,
        description: values.description,
        deadline: new Date(values.deadline).toISOString(),
        maxMarks: values.maxMarks
      });
      router.push("/teacher/assignments");
    } catch (err) {
      setServerError(err instanceof ApiError ? err.message : "Could not save the assignment.");
    }
  });

  return (
    <div>
      <PageHeader title="Edit assignment" description={query.data ? `${query.data.className} · ${query.data.subjectName}` : undefined} />

      {query.loading ? (
        <Skeleton className="h-96 max-w-2xl" />
      ) : query.error ? (
        <ErrorState message={query.error} onRetry={query.reload} />
      ) : (
        <Card className="max-w-2xl p-6">
          <form onSubmit={onSubmit} className="space-y-4">
            {serverError && <div className="rounded-md bg-rose-50 px-3 py-2 text-sm text-rose-700">{serverError}</div>}
            <FormField label="Title" error={errors.title?.message}>
              <input className={inputClass} {...register("title")} />
            </FormField>
            <FormField label="Description" error={errors.description?.message}>
              <textarea className={textareaClass} {...register("description")} />
            </FormField>
            <div className="grid gap-4 sm:grid-cols-2">
              <FormField label="Deadline" error={errors.deadline?.message}>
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
                Save changes
              </Button>
            </div>
          </form>
        </Card>
      )}
    </div>
  );
}
