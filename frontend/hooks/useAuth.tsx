"use client";

import { createContext, useCallback, useContext, useEffect, useMemo, useState } from "react";
import { api } from "@/lib/api";
import { clearSession, getStoredUser, getToken, storeSession } from "@/lib/auth";
import type { LoginResponse, Role, UserProfile } from "@/types";

// What any component can pull out of the auth context.
interface AuthContextValue {
  user: UserProfile | null;
  loading: boolean;
  login: (email: string, password: string) => Promise<UserProfile>;
  logout: () => void;
  hasRole: (...roles: Role[]) => boolean;
}

// React Context: state defined once at the top of the tree and readable at any depth,
// with no prop drilling. Undefined by default so useAuth can detect a missing provider.
const AuthContext = createContext<AuthContextValue | undefined>(undefined);

/**
 * Holds the signed-in user for the whole app and exposes login/logout. Wrapped around
 * everything in app/layout.tsx, so every page shares one source of truth for identity.
 */
export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<UserProfile | null>(null);
  const [loading, setLoading] = useState(true);

  // Runs once on mount: restores a session from localStorage after a page refresh,
  // since a reload wipes all in-memory React state.
  useEffect(() => {
    const token = getToken();
    if (!token) {
      setLoading(false);
      return;
    }
    // Trust stored profile for first paint, then confirm it against the API.
    setUser(getStoredUser());
    api
      .get<UserProfile>("/api/auth/me")
      .then((profile) => {
        setUser(profile);
        storeSession(token, profile);
      })
      // The token was rejected (expired, or the account was deactivated) — drop the
      // stale session rather than leaving the UI in a signed-in state that cannot act.
      .catch(() => {
        clearSession();
        setUser(null);
      })
      .finally(() => setLoading(false));
  }, []);

  // Called by the login page. Stores the session and updates state; the caller decides
  // where to navigate afterwards, using homePathForRole.
  const login = useCallback(async (email: string, password: string) => {
    const result = await api.post<LoginResponse>("/api/auth/login", { email, password });
    storeSession(result.token, result.user);
    setUser(result.user);
    return result.user;
  }, []);

  // A hard navigation rather than a router push, so no stale per-user data survives
  // in memory after signing out.
  const logout = useCallback(() => {
    clearSession();
    setUser(null);
    window.location.href = "/login";
  }, []);

  // Convenience check for components that show or hide a control by role.
  const hasRole = useCallback(
    (...roles: Role[]) => (user ? roles.includes(user.role) : false),
    [user]
  );

  // Memoised so the context value is not a brand-new object on every render, which
  // would re-render every consumer needlessly.
  const value = useMemo(
    () => ({ user, loading, login, logout, hasRole }),
    [user, loading, login, logout, hasRole]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

/**
 * The hook components actually call. The throw turns "used outside AuthProvider"
 * into an immediate, obvious error instead of a confusing undefined further down.
 */
export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) throw new Error("useAuth must be used within an AuthProvider");
  return context;
}
