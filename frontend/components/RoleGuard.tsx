"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";
import { useAuth } from "@/hooks/useAuth";
import { homePathForRole } from "@/lib/auth";
import { AppShell } from "@/components/AppShell";
import type { Role } from "@/types";

/**
 * Client-side route protection. This is a usability layer only — every rule is also
 * enforced by the API, so a user who reaches a page out of role still cannot act.
 */
export function RoleGuard({ allow, children }: { allow: Role[]; children: React.ReactNode }) {
  const { user, loading } = useAuth();
  const router = useRouter();

  useEffect(() => {
    if (loading) return;
    if (!user) {
      router.replace("/login");
    } else if (!allow.includes(user.role)) {
      router.replace(homePathForRole(user.role));
    }
  }, [user, loading, allow, router]);

  if (loading || !user || !allow.includes(user.role)) {
    return (
      <div className="flex min-h-screen items-center justify-center text-sm text-slate-400">Loading…</div>
    );
  }

  return <AppShell>{children}</AppShell>;
}
