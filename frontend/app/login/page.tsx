"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { useAuth } from "@/hooks/useAuth";
import { homePathForRole } from "@/lib/auth";
import { ApiError } from "@/lib/api";
import { Button } from "@/components/ui";
import { FormField, inputClass } from "@/components/FormField";

const schema = z.object({
  email: z.string().email("Enter a valid email address."),
  password: z.string().min(1, "Password is required.")
});

type FormValues = z.infer<typeof schema>;

const demoAccounts = [
  { role: "Admin", email: "admin@example.com", password: "Admin@123" },
  { role: "Teacher", email: "teacher@example.com", password: "Teacher@123" },
  { role: "Student", email: "student@example.com", password: "Student@123" }
];

export default function LoginPage() {
  const { login, user, loading } = useAuth();
  const router = useRouter();
  const [serverError, setServerError] = useState<string | null>(null);

  // Someone who is already signed in has no business on the login screen.
  useEffect(() => {
    if (!loading && user) router.replace(homePathForRole(user.role));
  }, [loading, user, router]);

  const {
    register,
    handleSubmit,
    setValue,
    formState: { errors, isSubmitting }
  } = useForm<FormValues>({ resolver: zodResolver(schema) });

  const onSubmit = handleSubmit(async (values) => {
    setServerError(null);
    try {
      const user = await login(values.email, values.password);
      router.replace(homePathForRole(user.role));
    } catch (err) {
      setServerError(err instanceof ApiError ? err.message : "Unable to sign in.");
    }
  });

  return (
    <div className="flex min-h-screen items-center justify-center bg-slate-100 px-4">
      <div className="w-full max-w-sm">
        <div className="mb-6 text-center">
          <h1 className="text-2xl font-semibold text-slate-900">Assignment System</h1>
          <p className="mt-1 text-sm text-slate-500">Sign in to continue</p>
        </div>

        <form onSubmit={onSubmit} className="space-y-4 rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
          {serverError && (
            <div className="rounded-md bg-rose-50 px-3 py-2 text-sm text-rose-700">{serverError}</div>
          )}
          <FormField label="Email" htmlFor="email" error={errors.email?.message}>
            <input id="email" type="email" autoComplete="username" className={inputClass} {...register("email")} />
          </FormField>
          <FormField label="Password" htmlFor="password" error={errors.password?.message}>
            <input id="password" type="password" autoComplete="current-password" className={inputClass} {...register("password")} />
          </FormField>
          <Button type="submit" className="w-full" disabled={isSubmitting}>
            {isSubmitting ? "Signing in…" : "Sign in"}
          </Button>
        </form>

        <div className="mt-6 rounded-xl border border-slate-200 bg-white p-4 text-sm">
          <p className="mb-2 font-medium text-slate-700">Demo accounts</p>
          <ul className="space-y-1.5">
            {demoAccounts.map((a) => (
              <li key={a.email} className="flex items-center justify-between gap-2">
                <span className="text-slate-500">
                  {a.role}: {a.email}
                </span>
                <button
                  type="button"
                  className="text-xs font-medium text-brand-600 hover:text-brand-700"
                  onClick={() => {
                    setValue("email", a.email);
                    setValue("password", a.password);
                  }}
                >
                  Use
                </button>
              </li>
            ))}
          </ul>
        </div>
      </div>
    </div>
  );
}
