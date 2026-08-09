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

**Live demo:** <http://3.91.46.191> — deployed on AWS EC2 behind nginx, running the same
Docker stack as local development ([deployment details](#deployment-aws-ec2)). Sign in with
any of the [demo credentials](#demo-credentials) below; the API docs are at
<http://3.91.46.191/swagger>.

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
| Containerisation | Docker + Docker Compose | One command brings up database, API and frontend with healthchecks and startup ordering. |
| CI | GitHub Actions | Backend tests, frontend lint/build and the container builds run on every push and pull request. |
| Hosting | AWS EC2 (Ubuntu) + nginx reverse proxy | Single instance running the same compose stack; nginx fronts it so the app is one origin on port 80. |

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
.github/workflows/   CI: backend tests, frontend lint + build, image builds
docker-compose.yml   postgres + backend + frontend, with healthchecks
.env.example         template for ports, database credentials and the JWT key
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

For the Docker route, [Docker](https://docs.docker.com/get-docker/) with Compose v2 is the
only requirement. To run the parts individually you need:

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) — the version is pinned in
  `global.json`
- [Node.js 20+](https://nodejs.org/)
- PostgreSQL 14+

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

If a port is already in use on your machine, copy the root `.env.example` to `.env` and
change `FRONTEND_PORT`, `BACKEND_PORT` or `DB_PORT`. Compose picks them up automatically
and the API's CORS allowlist follows the frontend port, so no other file needs editing.
`DB_PORT` is the one to watch if you already run PostgreSQL locally — a container and a
local server cannot both own 5432. See [Configuration](#configuration) for the full list.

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
idempotent seeder on startup, so there is **no SQL to run by hand**. Both steps are
switches rather than a side effect of the environment name — set `Database__AutoMigrate`
or `Database__SeedDemoData` to `false` to skip either. The API listens on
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

The same command runs in CI on every push and pull request, so a regression fails the
build rather than waiting to be noticed.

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

## Deployment (AWS EC2)

The application is deployed to a single Amazon EC2 instance (Ubuntu, `t3.micro`, in
`us-east-1`) and runs the same Docker stack as local development, with nginx added in
front.

```
        :80                    internal docker network
browser ────► nginx ──┬──► frontend  (Next.js standalone, :3000)
                      └──► backend   (ASP.NET Core, :8080) ──► db (PostgreSQL, :5432)
                           /api, /health, /swagger
```

**Why nginx sits in front.** In development the browser talks to the API on its own port,
which means two origins and a CORS allowlist. In the deployed setup nginx serves the
frontend and reverse-proxies `/api`, `/health` and `/swagger` to the backend, so the whole
application is one origin on port 80. CORS stops being a moving part, the API port is not
exposed publicly, and the URL has no port number in it.

**Only nginx publishes a port.** PostgreSQL and the API are reachable only on the internal
Docker network — the database is never exposed to the internet. This is the one meaningful
difference from the committed `docker-compose.yml`, which publishes both for local
convenience. The deployed overrides live in a `docker-compose.override.yml` on the server,
so the committed compose file stays development-friendly.

**Configuration.** The JWT signing key and the database password are generated on the
server and kept in a root-owned `.env` beside the compose files. `docker-compose.yml`
reads both from the environment (`JWT_KEY`, `POSTGRES_PASSWORD`) and falls back to
`change-me` development values only when nothing is supplied, so the deployment never
depends on an edited copy of a tracked file. All containers run with
`restart: unless-stopped`, so the stack comes back by itself after a reboot.

**Images are built locally, not on the server.** The instance has under 1 GB of RAM and a
small root volume — not enough for the .NET SDK and Next.js build layers. Images are built
for `linux/amd64` on the development machine and streamed to the instance over SSH, which
keeps the server holding only the small runtime images:

```bash
# build for the server's architecture
docker buildx build --platform linux/amd64 -t ams-backend:live --load ./backend
docker buildx build --platform linux/amd64 \
  --build-arg NEXT_PUBLIC_API_BASE_URL=http://<host> \
  -t ams-frontend:live --load ./frontend

# ship them and restart
docker save ams-backend:live ams-frontend:live | gzip -1 \
  | ssh -i <key>.pem ubuntu@<host> 'gunzip | sudo docker load'
ssh -i <key>.pem ubuntu@<host> 'cd ~/app && sudo docker compose up -d'
```

`NEXT_PUBLIC_API_BASE_URL` is baked into the frontend bundle at build time, so changing the
public hostname means rebuilding the frontend image rather than just restarting it.

**Data persistence.** PostgreSQL writes to a named Docker volume (`pgdata`), so data
survives container replacement and redeploys — `docker compose down && up` leaves existing
rows intact. The API applies EF Core migrations and runs the idempotent seeder on startup,
so a fresh instance builds its own schema with no manual SQL. Moving the deployment to
`Production` means setting `Database__AutoMigrate=true` explicitly and leaving
`Database__SeedDemoData` off, since demo accounts have no place in a real database.

**Security-group ports.** Inbound `22` (SSH), `80` (HTTP) and `443` are open. Nothing else
needs to be.

---

## Demo credentials

| Role | Name | Email | Password |
|------|------|-------|----------|
| Admin | Md. Rafiqul Islam | `admin@example.com` | `Admin@123` |
| Teacher | Farhana Akter | `teacher@example.com` | `Teacher@123` |
| Student | Tanvir Ahmed | `student@example.com` | `Student@123` |

The seed also creates a second teacher, Md. Shahidul Alam (`teacher2@example.com`, same
password), and a second class, specifically so cross-account authorization can be
demonstrated: the second teacher is allocated to Grade 10 and is correctly forbidden from
touching the first teacher's Grade 9 assignments.

---

## Configuration

Everything below has a working default, so `docker compose up --build` needs no setup at
all. Copy `.env.example` to `.env` to override any of it.

| Variable | Default | Why you would change it |
| --- | --- | --- |
| `FRONTEND_PORT` | `3000` | The port is already taken on your machine. |
| `BACKEND_PORT` | `5080` | As above. The API's CORS allowlist follows this automatically. |
| `DB_PORT` | `5432` | You already run PostgreSQL locally — a container and a local server cannot both own the port. |
| `POSTGRES_USER` / `POSTGRES_PASSWORD` / `POSTGRES_DB` | `postgres` / `postgres` / `assignments` | Anything beyond local development. |
| `JWT_KEY` | a `change-me` development key | **Always, outside local development.** Anyone holding this key can mint a valid token for any account. Minimum 32 characters. |

The API itself reads three further switches from configuration (`appsettings.json`, or
environment variables such as `Database__AutoMigrate=false`):

| Setting | Default | Effect |
| --- | --- | --- |
| `Database:AutoMigrate` | on in Development, off elsewhere | Applies pending EF migrations at start-up. |
| `Database:SeedDemoData` | on in Development, off elsewhere | Inserts the demo accounts and coursework. Idempotent — existing rows are never overwritten. |
| `Swagger:Enabled` | on in Development, off elsewhere | Serves the interactive API docs at `/swagger`. |

Defaulting on in development is what lets a fresh clone come up with a working database.
Defaulting off elsewhere is deliberate: a production database should have migrations
applied as a considered step, and must never have demo accounts appear underneath it.

---

## Continuous integration

[`.github/workflows/ci.yml`](.github/workflows/ci.yml) runs on every push to `main`, on
every pull request, and on demand. Three jobs run in parallel:

- **Backend** — `dotnet restore`, `build` and `test` in Release against the SDK pinned by
  `global.json`. All 21 unit tests must pass.
- **Frontend** — `npm ci`, then ESLint with `--max-warnings 0`, then `npm run build`.
- **Docker** — `docker compose build`, which catches container-only breakage the other two
  jobs cannot see.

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
- **The live demo is served over plain HTTP.** A valid TLS certificate requires a domain
  name — certificate authorities do not issue them for bare IP addresses. Port 443 is open
  and ready, so pointing a domain at the instance is all that stands between the current
  setup and Let's Encrypt. Until then, treat the demo credentials as demo-only.
- **The deployed API runs in the `Development` environment.** That is no longer what
  enables migrations, seeding and Swagger — each is an explicit switch (see
  [Configuration](#configuration)) — but the deployment has not yet been moved over to
  `Production` settings with those switches set deliberately.
- The deployment is a single instance with no load balancer and no automated backups of
  the database volume. CI runs on every push (see [Continuous integration](#continuous-integration)),
  but deploys are still the manual build-and-ship steps documented above.
