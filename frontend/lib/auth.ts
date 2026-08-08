import type { Role, UserProfile } from "@/types";

const TOKEN_KEY = "asms.token";
const USER_KEY = "asms.user";

export function storeSession(token: string, user: UserProfile) {
  localStorage.setItem(TOKEN_KEY, token);
  localStorage.setItem(USER_KEY, JSON.stringify(user));
}

export function clearSession() {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(USER_KEY);
}

export function getToken(): string | null {
  if (typeof window === "undefined") return null;
  return localStorage.getItem(TOKEN_KEY);
}

export function getStoredUser(): UserProfile | null {
  if (typeof window === "undefined") return null;
  const raw = localStorage.getItem(USER_KEY);
  if (!raw) return null;
  try {
    return JSON.parse(raw) as UserProfile;
  } catch {
    return null;
  }
}

export function homePathForRole(role: Role): string {
  switch (role) {
    case "Admin":
      return "/admin/users";
    case "Teacher":
      return "/teacher/assignments";
    case "Student":
      return "/student/assignments";
    default:
      return "/dashboard";
  }
}
