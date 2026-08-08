# Assignment & Submission Management System

A role-based web application for schools and colleges to run the everyday loop of
coursework: teachers set assignments for the classes and subjects they are allocated to,
students submit their answers before a deadline, and teachers mark that work and hand back
feedback. An administrator sits above all of it, managing accounts, the class/subject
catalogue, and which teacher is responsible for what.

The goal is a tool that behaves the way a real school office expects: nobody sees work
that isn't theirs, deadlines are respected but late work is still captured rather than
lost, and student submissions can never be silently destroyed.

Author: **Md. Mostofa Nayon** — [github.com/MMNayon00](https://github.com/MMNayon00)

---

## Features by role

**Administrator**
- Create and manage users of every role; accounts are deactivated rather than deleted so
  history is preserved.
- Manage classes and the subjects that belong to them.
- Allocate a teacher to a subject within a class — the single source of truth for what a
  teacher may touch.
- Read-only visibility over every assignment and submission in the system.
- Toggle system policies such as whether students may edit submissions before the deadline.

**Teacher**
- Create, edit and delete assignments, but only for the class/subject pairs they are
  allocated to.
- Save work as a draft and publish it when ready.
- View submissions for their own assignments, award marks with feedback, and return a
  submission for resubmission.

**Student**
- See only published assignments for their own class.
- Submit a text answer, and revise it before the deadline when the policy allows.
- Track status, marks and feedback for everything they've submitted.

---

## Tech stack

| Layer | Choice | Why |
|-------|--------|-----|
| Frontend | Next.js (App Router) + React + TypeScript | File-based routing and server/client component split fit a role-segmented dashboard; TypeScript mirrors the API contract end to end. |
| Styling | Tailwind CSS | Fast, consistent styling without a separate design system to maintain. |
| Client forms | react-hook-form + zod | Ergonomic forms with schema validation that mirrors the server rules. |
| Backend | ASP.NET Core Web API (.NET 8), C# | Mature, strongly-typed platform with first-class DI, auth and EF Core support. |
| Architecture | Layered (Domain / Application / Infrastructure / Api) | Keeps business rules independent of HTTP and the database, which is what makes them unit-testable. |
| Database | PostgreSQL via EF Core (Npgsql) | Reliable relational store; code-first migrations keep schema in version control. |
| Auth | JWT bearer tokens | Stateless auth carrying role and class claims; enforced server-side on every endpoint. |
| Validation | FluentValidation | Declarative request validation surfaced through a consistent 422 envelope. |
| Logging | Serilog (console + rolling file) | Structured logs with a rolling file sink out of the box. |
| API docs | Swagger / OpenAPI | Interactive docs with a JWT **Authorize** button for manual testing. |
| Testing | xUnit + FluentAssertions + Moq | Readable assertions; SQLite in-memory + a fake clock keep the business-rule tests deterministic. |

---

## Project structure

```
backend/
  src/
    Api/             controllers, Program.cs, middleware, filters, JWT wiring
    Application/     DTOs, validators, service interfaces + implementations
    Domain/          entities, enums, domain exceptions, IClock
    Infrastructure/  DbContext, EF configurations, migrations, seeding, JWT + BCrypt
  tests/UnitTests/   xUnit tests for the business rules
frontend/
  app/               App Router pages (login, dashboard, admin/teacher/student)
  components/         shared UI (AppShell, DataTable, Modal, form controls, badges)
  hooks/             useAuth, useQuery
  lib/               api client, auth helpers, formatting
  types/             TypeScript mirrors of the backend DTOs
docs/                ERD (mermaid) and schema.sql fallback export
docker-compose.yml   postgres + backend + frontend, with healthchecks
```

**Why business logic lives in the service layer.** Controllers are deliberately thin —
they translate HTTP to a service call and back. Every rule (who may act on what, deadline
handling, marks ranges) lives in `Application` services that receive the current user as a
plain argument rather than reaching into `HttpContext`. That single decision is what lets
the whole rule set be tested without spinning up a web server, and it keeps authorization
in one place instead of scattered across controllers.

---

## Data model

See [docs/ERD.md](docs/ERD.md) for the full diagram. In short:

```mermaid
erDiagram
    Class ||--o{ Subject : has
    Class ||--o{ User : "students"
    User  ||--o{ TeacherAssignment : teaches
    Subject ||--o{ TeacherAssignment : "taught in"
    Class ||--o{ Assignment : for
    Subject ||--o{ Assignment : in
    Assignment ||--o{ Submission : receives
    User ||--o{ Submission : submits
```

**Why teacher allocation is a join entity.** A teacher rarely maps to one class or one
subject — they teach several subjects, sometimes across several classes, and a class is
taught by many teachers. Modelling this as a `TeacherAssignment` row (teacher × subject ×
class) captures that many-to-many reality directly. It also turns authorization into a
trivial, index-backed membership check: "is there an allocation row for this teacher, this
class and this subject?" No flags on the user, no denormalised lists to keep in sync.

**Why the single-submission rule is a database constraint.** "One submission per student
per assignment" is enforced by a unique index on `Submission (AssignmentId, StudentId)`,
not only by an application check. Application checks race under concurrency — two requests
can both read "no submission yet" and both insert. The unique index is the backstop that
makes the invariant true regardless of timing; the service still does a friendly pre-check
so the normal path returns a clear `409` rather than a raw constraint violation.

**Why subjects are scoped to a class.** "Grade 9 Mathematics" and "Grade 10 Mathematics"
are genuinely different offerings with different assignments and teachers. Rather than a
global subject list plus a separate mapping, each `Subject` carries its `ClassId`, and
subject codes are unique per class. This keeps the catalogue unambiguous and lets an
assignment reference a single subject that already implies its class.

All timestamps are stored in UTC (`timestamptz`) and rendered in the browser's local
timezone. Deletes use `Restrict` wherever a cascade could destroy student work.

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 20+](https://nodejs.org/)
- PostgreSQL 14+ (or Docker, to use the bundled `docker-compose.yml`)

---

## Getting started

### Option A — Docker (whole stack in one command)

```bash
docker compose up --build
```

This starts PostgreSQL, the API and the frontend. The API waits for the database to be
healthy, then applies migrations and seeds demo data automatically. When it's up:

- Frontend: <http://localhost:3000>
- API + Swagger: <http://localhost:5080/swagger>

If either port is already in use on your machine, copy the root `.env.example` to `.env`
and change `FRONTEND_PORT` / `BACKEND_PORT`. Compose picks them up automatically and the
API's CORS allowlist follows the frontend port, so no other file needs editing.

### Option B — Run each part locally

**1. Database.** Start PostgreSQL and create a database (any name; match your connection
string):

```bash
createdb assignments
```

**2. Configure the backend.** The development defaults in
`backend/src/Api/appsettings.Development.json` point at
`Host=localhost;Port=5432;Database=assignments;Username=postgres;Password=postgres` and use
a throwaway dev signing key. To override anything, copy `backend/.env.example` and export
the variables (for example `ConnectionStrings__Default` and `Jwt__Key`). No real secrets
are committed — production values are expected to come from the environment.

**3. Run the API.**

```bash
cd backend/src/Api
dotnet run
```

In the `Development` environment the API applies any pending migrations and runs the
idempotent seeder on startup, so there is **no SQL to run by hand**. The API listens on
<http://localhost:5080>.

> Prefer to apply migrations explicitly? `dotnet ef database update --project
> ../Infrastructure --startup-project .` does the same thing. Seeding still runs on
> startup.

**4. Configure and run the frontend.**

```bash
cd frontend
cp .env.example .env.local   # NEXT_PUBLIC_API_BASE_URL defaults to http://localhost:5080
npm install
npm run dev
```

Open <http://localhost:3000>.

---

## Using Swagger and the Authorize button

1. Open <http://localhost:5080/swagger>.
2. Call `POST /api/auth/login` with a demo account and copy the `token` from the response.
3. Click **Authorize** (top right), paste the token (just the token — no `Bearer` prefix),
   and confirm.
4. Every subsequent request is sent with the bearer token, so role-protected endpoints
   work directly from the docs.

---

## Running the tests

```bash
cd backend
dotnet test
```

The suite uses xUnit with an SQLite in-memory database (the real EF Core model and its
constraints) plus a `FakeClock`, so deadline behaviour is deterministic and there is no
time flakiness. It covers, at minimum:

- login succeeds with valid credentials and the token carries the correct role;
- login fails on a wrong password, and an inactive user cannot log in;
- a student is forbidden from a teacher operation, and a teacher cannot act on another
  teacher's assignment;
- a teacher cannot create an assignment for a class/subject they don't teach;
- a student's assignment list excludes drafts and other classes;
- deleting an assignment that has submissions is blocked;
- a first submission succeeds, a second is rejected;
- pre-deadline submissions are on time, post-deadline ones are flagged late;
- editing is allowed before the deadline only when the policy permits it, and blocked
  after the deadline or when the policy is off;
- a returned submission grants exactly one further edit;
- marks within range are accepted and set the status to `Graded` with feedback stored,
  while marks above the maximum and negative marks are rejected.

---

## Demo credentials

| Role | Email | Password |
|------|-------|----------|
| Admin | `admin@example.com` | `Admin@123` |
| Teacher | `teacher@example.com` | `Teacher@123` |
| Student | `student@example.com` | `Student@123` |

The seed also creates a second teacher (`teacher2@example.com`, same password) and a second
class, specifically so cross-account authorization can be demonstrated: the second teacher
is allocated to Grade 10 and is correctly forbidden from touching the first teacher's
Grade 9 assignments.

---

## Assumptions

- **Late submissions are accepted, not rejected.** A submission after the deadline is still
  stored, flagged `IsLate = true`. Losing a student's work because they were a minute late
  is worse than recording that it was late; the flag lets teachers apply their own policy.
- **Editing before the deadline is a policy, not a given.** The
  `AllowSubmissionEditBeforeDeadline` admin setting controls whether students may revise a
  submission. When enabled, edits are allowed up to the deadline; after the deadline,
  editing is closed regardless.
- **A returned submission earns exactly one more edit.** When a teacher returns work for
  resubmission, the student may edit once more even past the deadline. After that edit the
  submission returns to the normal `Submitted` state and the standard rules apply again.
- **Deleting an assignment with submissions is blocked.** Rather than cascade-deleting
  student work, the API refuses the delete with a clear message. Assignments must be empty
  to be removed.
- **Subjects belong to a single class.** Codes are unique per class, and an assignment's
  class is implied by its subject.
- **Answers are text-only.** `Submission.FileUrl` is modelled and carried through the DTOs,
  but file upload/storage is intentionally not wired — the UI captures a text answer. The
  field is in place so attachments can be added without a schema change.
- **There is no public self-registration.** Accounts are created by an administrator; this
  is an internal school tool, not a public sign-up product.
- **All timestamps are stored in UTC** (`timestamptz`) and converted to the viewer's local
  timezone in the browser.

---

## Known limitations

- File attachments are modelled but not implemented (see the text-only assumption above).
- JWTs are short-lived access tokens with no refresh-token flow; when a token expires the
  user is redirected to log in again.
- The frontend keeps the token in `localStorage` for simplicity. For a production
  deployment an httpOnly cookie strategy would be preferable against XSS.
- Pagination is offset-based, which is fine at this scale but would want a keyset approach
  for very large datasets.
- There is no email delivery (e.g. for account creation or deadline reminders); it's out
  of scope for this deliverable.
- Automated tests focus on the backend business rules; the frontend is type-checked and
  builds cleanly but does not yet have component/E2E tests.
