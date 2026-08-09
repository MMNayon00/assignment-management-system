import { clearSession, getToken } from "@/lib/auth";

// Base URL of the .NET API. NEXT_PUBLIC_ prefixed variables are the only ones Next.js
// exposes to browser code, and the localhost fallback keeps local dev zero-config.
const API_BASE = process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5080";

/**
 * Error type for a failed API call. Carrying the HTTP status and the per-field
 * validation messages means UI code can branch on `err.status` and render
 * `err.errors` instead of parsing strings.
 */
export class ApiError extends Error {
  status: number;
  errors: string[];

  constructor(message: string, status: number, errors: string[] = []) {
    super(message);
    this.status = status;
    this.errors = errors;
  }
}

// Everything a caller can vary about a request.
interface RequestOptions {
  method?: string;
  body?: unknown;
  query?: Record<string, string | number | boolean | undefined | null>;
}

/**
 * Joins the base URL with the path and appends the query string, skipping empty
 * values so a blank search box does not produce "?search=".
 */
function buildUrl(path: string, query?: RequestOptions["query"]): string {
  const url = new URL(path.startsWith("http") ? path : `${API_BASE}${path}`);
  if (query) {
    for (const [key, value] of Object.entries(query)) {
      if (value !== undefined && value !== null && value !== "") {
        url.searchParams.set(key, String(value));
      }
    }
  }
  return url.toString();
}

/**
 * The single place every network call goes through. It centralises four concerns
 * that would otherwise be repeated in every component:
 *   1. attaching the bearer token
 *   2. JSON encoding and decoding
 *   3. handling an expired session
 *   4. turning any failure into a typed ApiError
 *
 * The <T> generic is the expected response shape — a compile-time promise only;
 * nothing validates the body at runtime.
 */
export async function apiFetch<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const token = getToken();
  const headers: Record<string, string> = { "Content-Type": "application/json" };
  // Attach the JWT when signed in; anonymous calls (login) simply omit it.
  if (token) headers.Authorization = `Bearer ${token}`;

  const response = await fetch(buildUrl(path, options.query), {
    method: options.method ?? "GET",
    headers,
    body: options.body !== undefined ? JSON.stringify(options.body) : undefined,
    // Never serve a cached response: this data changes and is per-user.
    cache: "no-store"
  });

  // A 401 means the token is missing or expired: drop the session and bounce to login.
  if (response.status === 401) {
    clearSession();
    if (typeof window !== "undefined" && window.location.pathname !== "/login") {
      window.location.href = "/login";
    }
    throw new ApiError("Your session has expired. Please sign in again.", 401);
  }

  // 204 No Content (e.g. after a DELETE) has no body to parse.
  if (response.status === 204) {
    return undefined as T;
  }

  // Guard against parsing a non-JSON error page as JSON.
  const isJson = response.headers.get("content-type")?.includes("application/json");
  const payload = isJson ? await response.json() : null;

  // Any other 4xx/5xx: unwrap the ApiError envelope the backend sends.
  if (!response.ok) {
    const message = payload?.message ?? "Something went wrong. Please try again.";
    const errors: string[] = payload?.errors ?? [];
    throw new ApiError(message, response.status, errors);
  }

  return payload as T;
}

/**
 * Thin verb-named wrappers so calling code reads as api.get<UserDto[]>("/api/users")
 * rather than spelling out an options object every time.
 */
export const api = {
  get: <T>(path: string, query?: RequestOptions["query"]) => apiFetch<T>(path, { query }),
  post: <T>(path: string, body?: unknown) => apiFetch<T>(path, { method: "POST", body }),
  put: <T>(path: string, body?: unknown) => apiFetch<T>(path, { method: "PUT", body }),
  patch: <T>(path: string, body?: unknown) => apiFetch<T>(path, { method: "PATCH", body }),
  del: <T>(path: string) => apiFetch<T>(path, { method: "DELETE" })
};
