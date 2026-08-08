"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useAuth } from "@/hooks/useAuth";
import type { Role } from "@/types";

interface NavItem {
  label: string;
  href: string;
  roles: Role[];
}

const NAV: NavItem[] = [
  { label: "Dashboard", href: "/dashboard", roles: ["Admin", "Teacher", "Student"] },
  { label: "Users", href: "/admin/users", roles: ["Admin"] },
  { label: "Classes", href: "/admin/classes", roles: ["Admin"] },
  { label: "Subjects", href: "/admin/subjects", roles: ["Admin"] },
  { label: "Teacher allocations", href: "/admin/teacher-assignments", roles: ["Admin"] },
  { label: "All assignments", href: "/admin/assignments", roles: ["Admin"] },
  { label: "Settings", href: "/admin/settings", roles: ["Admin"] },
  { label: "My assignments", href: "/teacher/assignments", roles: ["Teacher"] },
  { label: "Assignments", href: "/student/assignments", roles: ["Student"] },
  { label: "My results", href: "/student/results", roles: ["Student"] }
];

export function AppShell({ children }: { children: React.ReactNode }) {
  const { user, logout } = useAuth();
  const pathname = usePathname();

  const items = NAV.filter((item) => (user ? item.roles.includes(user.role) : false));

  return (
    <div className="min-h-screen bg-slate-50">
      <header className="border-b border-slate-200 bg-white">
        <div className="mx-auto flex max-w-7xl items-center justify-between px-4 py-3">
          <div className="flex items-center gap-2">
            <span className="flex h-8 w-8 items-center justify-center rounded-lg bg-brand-600 text-sm font-bold text-white">
              A
            </span>
            <span className="text-sm font-semibold text-slate-800">Assignment System</span>
          </div>
          {user && (
            <div className="flex items-center gap-3 text-sm">
              <div className="hidden text-right sm:block">
                <p className="font-medium text-slate-700">{user.fullName}</p>
                <p className="text-xs text-slate-400">{user.role}</p>
              </div>
              <button onClick={logout} className="rounded-md px-3 py-1.5 text-slate-600 ring-1 ring-inset ring-slate-300 hover:bg-slate-50">
                Sign out
              </button>
            </div>
          )}
        </div>
      </header>

      <div className="mx-auto flex max-w-7xl flex-col gap-6 px-4 py-6 lg:flex-row">
        <aside className="lg:w-56 lg:flex-shrink-0">
          <nav className="flex flex-wrap gap-1 lg:flex-col">
            {items.map((item) => {
              const active = pathname === item.href || pathname.startsWith(`${item.href}/`);
              return (
                <Link
                  key={item.href}
                  href={item.href}
                  className={`rounded-md px-3 py-2 text-sm font-medium transition ${
                    active ? "bg-brand-50 text-brand-700" : "text-slate-600 hover:bg-slate-100"
                  }`}
                >
                  {item.label}
                </Link>
              );
            })}
          </nav>
        </aside>
        <main className="min-w-0 flex-1">{children}</main>
      </div>
    </div>
  );
}
