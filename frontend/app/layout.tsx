import type { Metadata } from "next";
import "./globals.css";
import { AuthProvider } from "@/hooks/useAuth";

// Next.js reads this export to fill in the <title> and meta description — no manual
// <head> markup required.
export const metadata: Metadata = {
  title: "Assignment & Submission Management",
  description: "Role-based assignment and submission management for schools and colleges."
};

/**
 * The root layout wraps every page in the app. Two jobs:
 *   - provide the <html>/<body> shell and the global stylesheet
 *   - mount AuthProvider at the very top, so any page can read the signed-in user
 */
export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="en">
      <body>
        <AuthProvider>{children}</AuthProvider>
      </body>
    </html>
  );
}
