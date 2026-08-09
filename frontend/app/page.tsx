"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";
import { useAuth } from "@/hooks/useAuth";
import { homePathForRole } from "@/lib/auth";

/**
 * The "/" route. It renders nothing of its own — it just works out where the visitor
 * belongs and sends them there: their role's home page if signed in, login if not.
 */
export default function IndexPage() {
  const { user, loading } = useAuth();
  const router = useRouter();

  useEffect(() => {
    // Wait for the session to be restored before deciding, or every refresh lands on login.
    if (loading) return;
    router.replace(user ? homePathForRole(user.role) : "/login");
  }, [user, loading, router]);

  // Briefly visible while that decision is being made.
  return <div className="flex min-h-screen items-center justify-center text-sm text-slate-400">Loading…</div>;
}
