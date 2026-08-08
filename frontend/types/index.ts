export type Role = "Admin" | "Teacher" | "Student";

export type AssignmentStatus = "Draft" | "Published";

export type SubmissionStatus = "Submitted" | "Graded" | "ReturnedForResubmission";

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

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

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

export interface AppSettingsDto {
  allowSubmissionEditBeforeDeadline: boolean;
}
