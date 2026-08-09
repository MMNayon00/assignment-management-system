"use client";

import Link from "next/link";
import { RoleGuard } from "@/components/RoleGuard";
import { Card, PageHeader, Skeleton } from "@/components/ui";
import { useAuth } from "@/hooks/useAuth";
import { useCountUp } from "@/hooks/useCountUp";
import { useQuery } from "@/hooks/useQuery";
import { api } from "@/lib/api";
import type { PagedResult } from "@/types";

/**
 * One clickable metric tile. The whole card is a link, so the number and its label
 * are a single target rather than a tiny hit area.
 */
function Stat({ label, value, href }: { label: string; value: number | string; href: string }) {
  // Hooks cannot be called conditionally, so always run the count-up and fall
  // back to rendering the raw value when the stat is not numeric.
  const isNumeric = typeof value === "number";
  const counted = useCountUp(isNumeric ? value : 0);

  return (
    <Link href={href}>
      <Card className="p-5 transition hover:border-brand-300 hover:shadow">
        <p className="text-sm text-slate-500">{label}</p>
        {/* aria-label carries the final figure so assistive tech announces the
            result once rather than every intermediate frame. */}
        <p
          className="mt-2 text-3xl font-semibold tabular-nums text-slate-900"
          aria-label={isNumeric ? `${label}: ${value}` : undefined}
        >
          <span aria-hidden={isNumeric || undefined}>{isNumeric ? counted : value}</span>
        </p>
      </Card>
    </Link>
  );
}

/**
 * Asks any list endpoint for a single row purely to read totalCount off the paging
 * envelope — a count without transferring the rows themselves.
 */
function countOf(path: string) {
  return api.get<PagedResult<unknown>>(path, { page: 1, pageSize: 1 }).then((r) => r.totalCount);
}

/**
 * Each role gets its own dashboard component showing the numbers it can act on.
 *
 * Promise.all fires the counts concurrently, so four endpoints cost roughly one
 * round trip rather than four in sequence.
 */
function AdminDashboard() {
  const { data, loading } = useQuery(
    () =>
      Promise.all([
        countOf("/api/users"),
        countOf("/api/classes"),
        countOf("/api/subjects"),
        countOf("/api/assignments")
      ]),
    []
  );

  // Skeletons sized like the real tiles, so the layout does not jump when data lands.
  if (loading || !data) {
    return <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">{[0, 1, 2, 3].map((i) => <Skeleton key={i} className="h-28" />)}</div>;
  }

  const [users, classes, subjects, assignments] = data;
  return (
    <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
      <Stat label="Users" value={users} href="/admin/users" />
      <Stat label="Classes" value={classes} href="/admin/classes" />
      <Stat label="Subjects" value={subjects} href="/admin/subjects" />
      <Stat label="Assignments" value={assignments} href="/admin/assignments" />
    </div>
  );
}

// A teacher sees only their own assignments — the same /api/assignments endpoint the
// admin dashboard calls, narrowed server-side by their allocations.
function TeacherDashboard() {
  const { data, loading } = useQuery(() => countOf("/api/assignments"), []);
  if (loading || data === null) return <Skeleton className="h-28 max-w-xs" />;
  return (
    <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
      <Stat label="My assignments" value={data} href="/teacher/assignments" />
    </div>
  );
}

// A student sees what is set for their class, and how much they have handed in.
function StudentDashboard() {
  const { data, loading } = useQuery(
    () => Promise.all([countOf("/api/assignments/available"), countOf("/api/submissions/mine")]),
    []
  );
  if (loading || !data) {
    return <div className="grid gap-4 sm:grid-cols-2">{[0, 1].map((i) => <Skeleton key={i} className="h-28" />)}</div>;
  }
  const [available, submissions] = data;
  return (
    <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
      <Stat label="Assignments for my class" value={available} href="/student/assignments" />
      <Stat label="My submissions" value={submissions} href="/student/results" />
    </div>
  );
}

/**
 * The page itself is just the guard; the content is split out below so the hooks
 * inside it only run once the user is known to be allowed here.
 */
export default function DashboardPage() {
  return (
    <RoleGuard allow={["Admin", "Teacher", "Student"]}>
      <DashboardContent />
    </RoleGuard>
  );
}

// Picks the right dashboard for the signed-in role.
function DashboardContent() {
  const { user } = useAuth();
  if (!user) return null;

  return (
    <div>
      <PageHeader
        title={`Welcome, ${user.fullName.split(" ")[0]}`}
        description={
          user.role === "Student" && user.className
            ? `Signed in as a student in ${user.className}.`
            : `Signed in as ${user.role}.`
        }
      />
      {user.role === "Admin" && <AdminDashboard />}
      {user.role === "Teacher" && <TeacherDashboard />}
      {user.role === "Student" && <StudentDashboard />}
    </div>
  );
}
