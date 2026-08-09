// A hand-maintained mirror of the backend's DTOs. TypeScript types vanish at build
// time — they do not validate anything at runtime — but they mean a rename in a
// response shape shows up as a compile error rather than an undefined at runtime.
//
// Keep this file in step with backend/src/Application/Dtos/**.
export type Role = "Admin" | "Teacher" | "Student";

// Union-of-strings rather than a TS enum, because that is literally what the API
// sends: the C# enums are serialised via .ToString().
export type AssignmentStatus = "Draft" | "Published";

export type SubmissionStatus = "Submitted" | "Graded" | "ReturnedForResubmission";

// --- Auth ---------------------------------------------------------------
export interface UserProfile {
  id: string;
  fullName: string;
  email: string;
  role: Role;
  classId: string | null;
  className: string | null;
}

export interface LoginResponse {
  token: string;
  expiresAtUtc: string;
  user: UserProfile;
}

// The envelope every list endpoint returns. Generic so PagedResult<UserDto> and
// PagedResult<AssignmentDto> share one definition.
export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

// --- Admin catalogue -----------------------------------------------------
export interface UserDto {
  id: string;
  fullName: string;
  email: string;
  role: Role;
  isActive: boolean;
  classId: string | null;
  className: string | null;
  createdAt: string;
}

export interface ClassDto {
  id: string;
  name: string;
  code: string;
  subjectCount: number;
  studentCount: number;
}

export interface SubjectDto {
  id: string;
  name: string;
  code: string;
  classId: string;
  className: string;
}

export interface TeacherAssignmentDto {
  id: string;
  teacherId: string;
  teacherName: string;
  subjectId: string;
  subjectName: string;
  classId: string;
  className: string;
}

// --- Assignments ---------------------------------------------------------
// Two shapes for the same entity, matching the backend split: the full staff view,
// and the trimmed student view that folds in that student's own progress.
export interface AssignmentDto {
  id: string;
  title: string;
  description: string;
  deadline: string;
  maxMarks: number;
  status: AssignmentStatus;
  classId: string;
  className: string;
  subjectId: string;
  subjectName: string;
  createdByTeacherId: string;
  createdByTeacherName: string;
  submissionCount: number;
  createdAt: string;
}

export interface StudentAssignmentDto {
  id: string;
  title: string;
  description: string;
  deadline: string;
  maxMarks: number;
  subjectName: string;
  className: string;
  isPastDeadline: boolean;
  hasSubmitted: boolean;
  submissionStatus: SubmissionStatus | null;
  marks: number | null;
}

// --- Submissions ---------------------------------------------------------
export interface SubmissionDto {
  id: string;
  assignmentId: string;
  assignmentTitle: string;
  studentId: string;
  studentName: string;
  answerText: string;
  fileUrl: string | null;
  submittedAt: string;
  isLate: boolean;
  status: SubmissionStatus;
  marks: number | null;
  maxMarks: number;
  feedback: string | null;
}

// --- Settings ------------------------------------------------------------
export interface AppSettingsDto {
  allowSubmissionEditBeforeDeadline: boolean;
}
