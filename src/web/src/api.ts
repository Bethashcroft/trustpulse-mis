import { ApiError } from './apiError';
import { demoApi } from './demoApi';
import type {
  AnalyticsSummary,
  AttendanceCodeDefinition,
  AttendanceSession,
  AuditEvent,
  BehaviourIncident,
  ClassGroup,
  DemoAccount,
  IncidentCategory,
  IncidentSeverity,
  IncidentStatus,
  LoginResponse,
  RegisterResponse,
  SaveRegisterResponse,
  School,
  Student,
  UserProfile,
} from './types';

const API_BASE = import.meta.env.VITE_API_BASE_URL ?? '';
export const IS_DEMO_MODE = import.meta.env.VITE_DEMO_MODE === 'true';
export { ApiError };

let unauthorizedHandler: (() => void) | null = null;

export function setUnauthorizedHandler(handler: (() => void) | null) {
  unauthorizedHandler = handler;
}

async function request<T>(
  path: string,
  token: string | null,
  init: RequestInit = {},
): Promise<T> {
  const headers = new Headers(init.headers);
  if (init.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }
  if (token) {
    headers.set('Authorization', `Bearer ${token}`);
  }

  const res = await fetch(`${API_BASE}${path}`, { ...init, headers });

  if (!res.ok) {
    if (res.status === 401 && token && unauthorizedHandler) {
      unauthorizedHandler();
    }
    let message = `Request failed (${res.status})`;
    try {
      const problem = await res.json();
      if (problem?.detail) message = problem.detail;
      else if (problem?.title) message = problem.title;
    } catch {
      // ignore non-JSON error bodies
    }
    throw new ApiError(res.status, message);
  }

  if (res.status === 204) {
    return undefined as T;
  }

  return (await res.json()) as T;
}

const httpApi = {
  getDemoAccounts: () => request<DemoAccount[]>('/api/auth/demo-accounts', null),

  login: (email: string, password: string) =>
    request<LoginResponse>('/api/auth/login', null, {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    }),

  me: (token: string) => request<UserProfile>('/api/auth/me', token),

  getAttendanceCodes: (token: string) =>
    request<AttendanceCodeDefinition[]>('/api/attendance-codes', token),

  getSchools: (token: string) => request<School[]>('/api/schools', token),

  getClasses: (token: string, schoolId?: string) => {
    const qs = schoolId ? `?schoolId=${encodeURIComponent(schoolId)}` : '';
    return request<ClassGroup[]>(`/api/classes${qs}`, token);
  },

  getStudents: (token: string, params?: { schoolId?: string; classGroupId?: string; search?: string }) => {
    const query = new URLSearchParams();
    if (params?.schoolId) query.set('schoolId', params.schoolId);
    if (params?.classGroupId) query.set('classGroupId', params.classGroupId);
    if (params?.search) query.set('search', params.search);
    const qs = query.toString() ? `?${query.toString()}` : '';
    return request<Student[]>(`/api/students${qs}`, token);
  },

  getRegister: (token: string, classGroupId: string, date: string, session: AttendanceSession) => {
    const qs = new URLSearchParams({ classGroupId, date, session }).toString();
    return request<RegisterResponse>(`/api/registers?${qs}`, token);
  },

  saveRegister: (
    token: string,
    payload: {
      classGroupId: string;
      date: string;
      session: AttendanceSession;
      marks: Array<{ studentId: string; code: string; note: string | null }>;
    },
  ) =>
    request<SaveRegisterResponse>('/api/registers', token, {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),

  getIncidents: (
    token: string,
    params?: { schoolId?: string; category?: string; status?: string; search?: string },
  ) => {
    const query = new URLSearchParams();
    if (params?.schoolId) query.set('schoolId', params.schoolId);
    if (params?.category) query.set('category', params.category);
    if (params?.status) query.set('status', params.status);
    if (params?.search) query.set('search', params.search);
    const qs = query.toString() ? `?${query.toString()}` : '';
    return request<BehaviourIncident[]>(`/api/incidents${qs}`, token);
  },

  createIncident: (
    token: string,
    payload: {
      studentId: string;
      category: IncidentCategory;
      severity: IncidentSeverity;
      summary: string;
    },
  ) =>
    request<BehaviourIncident>('/api/incidents', token, {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  updateIncident: (
    token: string,
    id: string,
    payload: { severity?: IncidentSeverity; summary?: string; status?: IncidentStatus },
  ) =>
    request<BehaviourIncident>(`/api/incidents/${id}`, token, {
      method: 'PATCH',
      body: JSON.stringify(payload),
    }),

  deleteIncident: (token: string, id: string) =>
    request<void>(`/api/incidents/${id}`, token, {
      method: 'DELETE',
    }),

  getAnalyticsSummary: (token: string, schoolId?: string) => {
    const qs = schoolId ? `?schoolId=${encodeURIComponent(schoolId)}` : '';
    return request<AnalyticsSummary>(`/api/analytics/summary${qs}`, token);
  },

  getAuditEvents: (token: string, schoolId?: string, limit = 30) => {
    const query = new URLSearchParams({ limit: String(limit) });
    if (schoolId) query.set('schoolId', schoolId);
    return request<AuditEvent[]>(`/api/audit-events?${query.toString()}`, token);
  },
};

export const api = IS_DEMO_MODE ? demoApi : httpApi;
