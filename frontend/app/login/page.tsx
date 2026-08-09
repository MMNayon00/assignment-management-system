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

// Zod schema describing a valid form. Two things come out of one definition: the
// runtime validation react-hook-form runs, and the FormValues type below.
const schema = z.object({
  email: z.string().email("Enter a valid email address."),
  password: z.string().min(1, "Password is required.")
});

// Type derived from the schema, so the two can never fall out of step.
type FormValues = z.infer<typeof schema>;

// Seeded credentials, offered as one-click fills. A convenience for reviewing the
// demo — it would not ship in a real deployment.
const demoAccounts = [
  { role: "Admin", email: "admin@example.com", password: "Admin@123" },
  { role: "Teacher", email: "teacher@example.com", password: "Teacher@123" },
  { role: "Student", email: "student@example.com", password: "Student@123" }
];

/**
 * The sign-in screen. The only page outside RoleGuard, since it must be reachable
 * without a session.
 */
export default function LoginPage() {
  const { login, user, loading } = useAuth();
  const router = useRouter();
  // Errors from the API (wrong password, deactivated account) are kept separately
  // from the field-level validation errors react-hook-form owns.
  const [serverError, setServerError] = useState<string | null>(null);

  // Someone who is already signed in has no business on the login screen.
  useEffect(() => {
    if (!loading && user) router.replace(homePathForRole(user.role));
  }, [loading, user, router]);

  const {
    // register  - wires an input to the form
    // handleSubmit - validates, then calls our handler only if the form is valid
    // setValue  - fills a field programmatically (used by the demo buttons)
    // errors / isSubmitting - what the UI renders
    register,
    handleSubmit,
    setValue,
    formState: { errors, isSubmitting }
  } = useForm<FormValues>({ resolver: zodResolver(schema) });

  // Runs only after Zod validation passes. On success, send the user to the home page
  // for whatever role the API says they have.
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
          {/* Server-side failure, shown above the fields. */}
          {serverError && (
            <div className="rounded-md bg-rose-50 px-3 py-2 text-sm text-rose-700">{serverError}</div>
          )}
          <FormField label="Email" htmlFor="email" error={errors.email?.message}>
            <input id="email" type="email" autoComplete="username" className={inputClass} {...register("email")} />
          </FormField>
          <FormField label="Password" htmlFor="password" error={errors.password?.message}>
            <input id="password" type="password" autoComplete="current-password" className={inputClass} {...register("password")} />
          </FormField>
          {/* Disabled while the request is in flight, which prevents a double submit. */}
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
