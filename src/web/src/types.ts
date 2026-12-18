export type UserRole = 'TrustAdmin' | 'SchoolAdmin' | 'Teacher';
export type AttendanceSession = 'AM' | 'PM';
export type IncidentCategory = 'Positive' | 'Disruption' | 'Homework' | 'Safeguarding';
export type IncidentSeverity = 'Low' | 'Medium' | 'High';
export type IncidentStatus = 'Open' | 'Reviewed' | 'Resolved';

export interface UserProfile {
  id: string;
  email: string;
  fullName: string;
  role: UserRole;
  schoolId: string | null;
  schoolName: string | null;
}

export interface LoginResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: UserProfile;
}

export interface DemoAccount {
  email: string;
  fullName: string;
  role: UserRole;
  scopeLabel: string;
}

export interface AttendanceCodeDefinition {
  code: string;
  label: string;
  category: string;
  countsAsPresent: boolean;
  sessionOnly: AttendanceSession | null;
}

export interface School {
  id: string;
  name: string;
  urn: string;
  phase: string;
  town: string;
}

export interface ClassGroup {
  id: string;
  schoolId: string;
  schoolName: string;
  name: string;
  yearGroup: number;
  subject: string;
  teacherId: string;
  teacherName: string;
  studentCount: number;
}

export interface Student {
  id: string;
  schoolId: string;
  schoolName: string;
  classGroupId: string;
  className: string;
  upn: string;
  firstName: string;
  lastName: string;
  fullName: string;
  yearGroup: number;
}

export interface RegisterStudentRow {
  studentId: string;
  upn: string;
  fullName: string;
  yearGroup: number;
  code: string | null;
  note: string | null;
  updatedAtUtc: string | null;
}

export interface RegisterResponse {
  classGroupId: string;
  className: string;
  schoolId: string;
  schoolName: string;
  date: string;
  session: AttendanceSession;
  markedCount: number;
  totalStudents: number;
  students: RegisterStudentRow[];
}

export interface SaveRegisterResponse {
  createdCount: number;
  updatedCount: number;
  unchangedCount: number;
  savedAtUtc: string;
}

export interface BehaviourIncident {
  id: string;
  schoolId: string;
  schoolName: string;
  studentId: string;
  studentName: string;
  studentUpn: string;
  className: string;
  yearGroup: number;
  category: IncidentCategory;
  severity: IncidentSeverity;
  summary: string;
  status: IncidentStatus;
  recordedByName: string;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface WeeklyAttendancePoint {
  weekStart: string;
  label: string;
  attendanceRate: number;
  presentSessions: number;
  totalSessions: number;
}

export interface SchoolComparison {
  schoolId: string;
  schoolName: string;
  town: string;
  studentCount: number;
  attendanceRate: number;
  persistentAbsenceCount: number;
  openIncidentsCount: number;
}

export interface PersistentAbsenceStudent {
  studentId: string;
  studentName: string;
  upn: string;
  schoolId: string;
  schoolName: string;
  className: string;
  yearGroup: number;
  presentSessions: number;
  totalSessions: number;
  attendanceRate: number;
}

export interface AnalyticsSummary {
  scopeLabel: string;
  totalStudents: number;
  overallAttendanceRate: number;
  totalSessionsRecorded: number;
  persistentAbsenceCount: number;
  openIncidentsCount: number;
  safeguardingOpenCount: number;
  weeklyTrend: WeeklyAttendancePoint[];
  persistentAbsenceAlerts: PersistentAbsenceStudent[];
  schoolComparisons: SchoolComparison[];
}

export interface AuditEvent {
  id: string;
  schoolId: string | null;
  schoolName: string | null;
  actorEmail: string;
  action: string;
  entityType: string;
  entityId: string;
  detailsJson: string;
  occurredAtUtc: string;
}
