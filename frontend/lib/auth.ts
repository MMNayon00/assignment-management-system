import type { Role, UserProfile } from "@/types";

// localStorage keys, namespaced so they cannot collide with anything else on the
// same origin. Values persist across tabs and browser restarts, which is what keeps
// a user signed in after a refresh.
const TOKEN_KEY = "asms.token";
const USER_KEY = "asms.user";

/** Saves the session after a successful login. The profile is cached alongside the
 * token purely so the first paint after a refresh can show a name immediately. */
export function storeSession(token: string, user: UserProfile) {
  localStorage.setItem(TOKEN_KEY, token);
  localStorage.setItem(USER_KEY, JSON.stringify(user));
}

/** Wipes the session on logout, or when the API reports the token is no longer valid. */
export function clearSession() {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(USER_KEY);
}

/** Reads the token. The window check matters: this module also runs during Next.js
 * server rendering, where localStorage does not exist. */
export function getToken(): string | null {
  if (typeof window === "undefined") return null;
  return localStorage.getItem(TOKEN_KEY);
}

/** Reads the cached profile. Returns null rather than throwing if the stored JSON is
 * corrupt, so a bad value logs the user out instead of crashing the app. */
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

/** Where each role lands after signing in — their most useful page, not a shared
 * dashboard. Also used by RoleGuard to bounce someone out of a page they may not see. */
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
