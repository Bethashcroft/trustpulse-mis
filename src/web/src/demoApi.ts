import { ApiError } from './apiError';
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
  PersistentAbsenceStudent,
  RegisterResponse,
  SaveRegisterResponse,
  School,
  SchoolComparison,
  Student,
  UserProfile,
  UserRole,
  WeeklyAttendancePoint,
} from './types';

const DEMO_PASSWORD = 'TrustPulse2026!';
const PRESENT_CODES = new Set(['/', '\\', 'L']);

const ATTENDANCE_CODES: AttendanceCodeDefinition[] = [
  { code: '/', label: 'Present (AM)', category: 'Present', countsAsPresent: true, sessionOnly: 'AM' },
  { code: '\\', label: 'Present (PM)', category: 'Present', countsAsPresent: true, sessionOnly: 'PM' },
  { code: 'L', label: 'Late (before register closed)', category: 'Present', countsAsPresent: true, sessionOnly: null },
  { code: 'I', label: 'Illness', category: 'Authorised Absence', countsAsPresent: false, sessionOnly: null },
  { code: 'M', label: 'Medical or dental appointment', category: 'Authorised Absence', countsAsPresent: false, sessionOnly: null },
  { code: 'U', label: 'Late (after register closed)', category: 'Unauthorised Absence', countsAsPresent: false, sessionOnly: null },
  { code: 'O', label: 'Unauthorised absence', category: 'Unauthorised Absence', countsAsPresent: false, sessionOnly: null },
  { code: 'N', label: 'Reason not yet established', category: 'Unauthorised Absence', countsAsPresent: false, sessionOnly: null },
];

interface StoredUser extends UserProfile {
  password: string;
}

interface StoredMark {
  schoolId: string;
  studentId: string;
  classGroupId: string;
  date: string;
  session: AttendanceSession;
  code: string;
  note: string | null;
  updatedAtUtc: string;
}

const OAKWOOD_ID = '11111111-1111-1111-1111-111111111101';
const BRAMPTON_ID = '11111111-1111-1111-1111-111111111102';
const RIVERSIDE_ID = '11111111-1111-1111-1111-111111111103';

const SCHOOLS: School[] = [
  { id: OAKWOOD_ID, name: 'Oakwood Academy', urn: '142801', phase: 'Secondary', town: 'Reading' },
  { id: BRAMPTON_ID, name: 'Brampton High', urn: '142802', phase: 'Secondary', town: 'Oxford' },
  { id: RIVERSIDE_ID, name: 'Riverside College', urn: '142803', phase: 'Secondary', town: 'Maidenhead' },
];

const USERS: StoredUser[] = [
  {
    id: '22222222-2222-2222-2222-222222222201',
    email: 'trust.admin@tvat.org.uk',
    fullName: 'Eleanor Shaw',
    role: 'TrustAdmin',
    schoolId: null,
    schoolName: null,
    password: DEMO_PASSWORD,
  },
  {
    id: '22222222-2222-2222-2222-222222222202',
    email: 'admin@oakwood.tvat.org.uk',
    fullName: 'David Patel',
    role: 'SchoolAdmin',
    schoolId: OAKWOOD_ID,
    schoolName: 'Oakwood Academy',
    password: DEMO_PASSWORD,
  },
  {
    id: '22222222-2222-2222-2222-222222222203',
    email: 's.clarke@oakwood.tvat.org.uk',
    fullName: 'Sarah Clarke',
    role: 'Teacher',
    schoolId: OAKWOOD_ID,
    schoolName: 'Oakwood Academy',
    password: DEMO_PASSWORD,
  },
  {
    id: '22222222-2222-2222-2222-222222222204',
    email: 'm.reid@oakwood.tvat.org.uk',
    fullName: 'Marcus Reid',
    role: 'Teacher',
    schoolId: OAKWOOD_ID,
    schoolName: 'Oakwood Academy',
    password: DEMO_PASSWORD,
  },
  {
    id: '22222222-2222-2222-2222-222222222205',
    email: 'admin@brampton.tvat.org.uk',
    fullName: 'Hannah Owen',
    role: 'SchoolAdmin',
    schoolId: BRAMPTON_ID,
    schoolName: 'Brampton High',
    password: DEMO_PASSWORD,
  },
  {
    id: '22222222-2222-2222-2222-222222222206',
    email: 'j.okafor@brampton.tvat.org.uk',
    fullName: 'James Okafor',
    role: 'Teacher',
    schoolId: BRAMPTON_ID,
    schoolName: 'Brampton High',
    password: DEMO_PASSWORD,
  },
  {
    id: '22222222-2222-2222-2222-222222222207',
    email: 'r.bhatia@riverside.tvat.org.uk',
    fullName: 'Riya Bhatia',
    role: 'Teacher',
    schoolId: RIVERSIDE_ID,
    schoolName: 'Riverside College',
    password: DEMO_PASSWORD,
  },
];

const CLASSES: ClassGroup[] = [
  { id: '33333333-3333-3333-3333-333333333301', schoolId: OAKWOOD_ID, schoolName: 'Oakwood Academy', name: '9A Maths', yearGroup: 9, subject: 'Mathematics', teacherId: '22222222-2222-2222-2222-222222222203', teacherName: 'Sarah Clarke', studentCount: 16 },
  { id: '33333333-3333-3333-3333-333333333302', schoolId: OAKWOOD_ID, schoolName: 'Oakwood Academy', name: '10B Maths', yearGroup: 10, subject: 'Mathematics', teacherId: '22222222-2222-2222-2222-222222222203', teacherName: 'Sarah Clarke', studentCount: 16 },
  { id: '33333333-3333-3333-3333-333333333303', schoolId: OAKWOOD_ID, schoolName: 'Oakwood Academy', name: '8C English', yearGroup: 8, subject: 'English', teacherId: '22222222-2222-2222-2222-222222222204', teacherName: 'Marcus Reid', studentCount: 16 },
  { id: '33333333-3333-3333-3333-333333333304', schoolId: BRAMPTON_ID, schoolName: 'Brampton High', name: '9A Science', yearGroup: 9, subject: 'Science', teacherId: '22222222-2222-2222-2222-222222222206', teacherName: 'James Okafor', studentCount: 16 },
  { id: '33333333-3333-3333-3333-333333333305', schoolId: BRAMPTON_ID, schoolName: 'Brampton High', name: '11B History', yearGroup: 11, subject: 'History', teacherId: '22222222-2222-2222-2222-222222222206', teacherName: 'James Okafor', studentCount: 16 },
  { id: '33333333-3333-3333-3333-333333333306', schoolId: RIVERSIDE_ID, schoolName: 'Riverside College', name: '7A Tutor', yearGroup: 7, subject: 'Pastoral', teacherId: '22222222-2222-2222-2222-222222222207', teacherName: 'Riya Bhatia', studentCount: 16 },
  { id: '33333333-3333-3333-3333-333333333307', schoolId: RIVERSIDE_ID, schoolName: 'Riverside College', name: '10A Computing', yearGroup: 10, subject: 'Computer Science', teacherId: '22222222-2222-2222-2222-222222222207', teacherName: 'Riya Bhatia', studentCount: 16 },
];

const FIRST_NAMES = [
  'Oliver', 'Amelia', 'George', 'Isla', 'Arthur', 'Ava', 'Noah', 'Freya',
  'Leo', 'Mia', 'Oscar', 'Willow', 'Muhammad', 'Sienna', 'Harry', 'Grace',
  'Theo', 'Lily', 'Jack', 'Poppy', 'Alfie', 'Evie', 'Charlie', 'Sophia',
  'Freddie', 'Daisy', 'Archie', 'Florence', 'Henry', 'Rosie', 'Lucas', 'Phoebe',
  'Thomas', 'Maya', 'Finley', 'Chloe', 'Aiden', 'Zara', 'Daniel', 'Imogen',
];

const LAST_NAMES = [
  'Bennett', 'Patel', 'Hughes', 'Okafor', 'Davies', 'Khan', 'Mitchell', 'Wright',
  'Thompson', 'Begum', 'Clarke', 'Kowalski', 'Taylor', 'Hussain', 'Evans', 'Brooks',
  'Walker', 'Singh', 'Roberts', 'Green', 'Hall', 'Wood', 'Turner', 'Cooper',
  'Ward', 'Morris', 'Bell', 'Murphy', 'Bailey', 'Carter', 'Richardson', 'Cox',
  'Howard', 'Price', 'Foster', 'Sanders', 'Jenkins', 'Perry', 'Powell', 'Long',
];

function mulberry32(seed: number) {
  let a = seed;
  return () => {
    a |= 0;
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

function getRecentWeekdays(count: number): string[] {
  const days: string[] = [];
  const d = new Date();
  while (days.length < count) {
    const day = d.getUTCDay();
    if (day !== 0 && day !== 6) {
      days.push(d.toISOString().slice(0, 10));
    }
    d.setUTCDate(d.getUTCDate() - 1);
  }
  return days.reverse();
}

function getMondayIso(iso: string): string {
  const d = new Date(`${iso}T00:00:00Z`);
  const diff = (d.getUTCDay() + 6) % 7;
  d.setUTCDate(d.getUTCDate() - diff);
  return d.toISOString().slice(0, 10);
}

function formatWeekLabel(iso: string): string {
  const d = new Date(`${iso}T00:00:00Z`);
  return d.toLocaleDateString('en-GB', { day: '2-digit', month: 'short', timeZone: 'UTC' });
}

function isPersistentAbsence(present: number, total: number): boolean {
  return total > 0 && present * 10 < total * 9;
}

// Build deterministic in-memory demo store matching SeedData.cs
function createInitialState() {
  const students: Student[] = [];
  let counter = 1;

  for (const cls of CLASSES) {
    for (let i = 0; i < 16; i++) {
      const firstName = FIRST_NAMES[(counter * 13) % FIRST_NAMES.length];
      const lastName = LAST_NAMES[(counter * 17) % LAST_NAMES.length];
      students.push({
        id: `44444444-4444-4444-4444-${String(counter).padStart(12, '0')}`,
        schoolId: cls.schoolId,
        schoolName: cls.schoolName,
        classGroupId: cls.id,
        className: cls.name,
        upn: `H8702026${String(counter).padStart(5, '0')}`,
        firstName,
        lastName,
        fullName: `${firstName} ${lastName}`,
        yearGroup: cls.yearGroup,
      });
      counter++;
    }
  }

  const rng = mulberry32(20261218);
  const schoolDays = getRecentWeekdays(30);
  const marks = new Map<string, StoredMark>();
  const paIndices = new Set([2, 9, 21, 37, 51, 64, 83, 98]);

  for (let idx = 0; idx < students.length; idx++) {
    const student = students[idx];
    const isPa = paIndices.has(idx);
    const schoolRate =
      student.schoolId === BRAMPTON_ID ? 0.065 : student.schoolId === OAKWOOD_ID ? 0.045 : 0.032;
    const absenceProb = isPa ? 0.17 : schoolRate;

    for (const day of schoolDays) {
      for (const session of ['AM', 'PM'] as AttendanceSession[]) {
        const roll = rng();
        let code: string;
        let note: string | null = null;

        if (roll < absenceProb) {
          const r = rng();
          if (r < 0.5) {
            code = 'I';
            note = 'Parent phoned absence line';
          } else if (r < 0.68) {
            code = 'M';
            note = 'Medical appointment confirmed';
          } else if (r < 0.85) {
            code = 'O';
            note = 'Unauthorised — follow up with tutor';
          } else if (r < 0.94) {
            code = 'U';
            note = 'Arrived after register closed';
          } else {
            code = 'N';
            note = 'Awaiting parent confirmation';
          }
        } else if (roll < absenceProb + 0.03) {
          code = 'L';
          note = 'Arrived 6 mins late';
        } else {
          code = session === 'AM' ? '/' : '\\';
        }

        const key = `${student.id}|${day}|${session}`;
        marks.set(key, {
          schoolId: student.schoolId,
          studentId: student.id,
          classGroupId: student.classGroupId,
          date: day,
          session,
          code,
          note,
          updatedAtUtc: `${day}T${session === 'AM' ? '09:10:00Z' : '13:35:00Z'}`,
        });
      }
    }
  }

  const templates: Array<{
    category: IncidentCategory;
    severity: IncidentSeverity;
    summary: string;
    status: IncidentStatus;
  }> = [
    { category: 'Positive', severity: 'Low', summary: 'Led peer revision group before mock assessment and supported two classmates.', status: 'Resolved' },
    { category: 'Disruption', severity: 'Medium', summary: 'Repeatedly talking over teacher explanation despite two verbal warnings; moved seats.', status: 'Open' },
    { category: 'Homework', severity: 'Low', summary: 'Weekly algebra worksheet not submitted on due date; detention booked for Thursday.', status: 'Reviewed' },
    { category: 'Safeguarding', severity: 'High', summary: 'Student appeared distressed after morning break; referred to Designated Safeguarding Lead.', status: 'Open' },
    { category: 'Positive', severity: 'Low', summary: 'Outstanding practical lab report and tidied shared equipment without being asked.', status: 'Resolved' },
    { category: 'Disruption', severity: 'High', summary: 'Refused to follow corridor instructions and walked out of lesson; pastoral team notified.', status: 'Reviewed' },
    { category: 'Homework', severity: 'Medium', summary: 'Third consecutive incomplete homework set; letter drafted for parents.', status: 'Open' },
    { category: 'Positive', severity: 'Low', summary: 'Volunteered to guide Year 6 visitors during open evening.', status: 'Resolved' },
    { category: 'Disruption', severity: 'Low', summary: 'Using mobile phone under desk during silent reading; device confiscated until 3:15pm.', status: 'Resolved' },
    { category: 'Safeguarding', severity: 'Medium', summary: 'Concern raised regarding persistent Monday morning lateness; pastoral check-in requested.', status: 'Reviewed' },
  ];

  const now = Date.now();
  const incidents: BehaviourIncident[] = [];
  const auditEvents: AuditEvent[] = [];

  for (let i = 0; i < 30; i++) {
    const student = students[(i * 11 + 2) % students.length];
    const cls = CLASSES.find((c) => c.id === student.classGroupId)!;
    const teacher = USERS.find((u) => u.id === cls.teacherId)!;
    const tpl = templates[i % templates.length];
    const createdMs = now - (i % 18) * 86_400_000 - (i % 6) * 3_600_000;
    const createdIso = new Date(createdMs).toISOString();

    const incident: BehaviourIncident = {
      id: `55555555-5555-5555-5555-${String(i + 1).padStart(12, '0')}`,
      schoolId: student.schoolId,
      schoolName: student.schoolName,
      studentId: student.id,
      studentName: student.fullName,
      studentUpn: student.upn,
      className: student.className,
      yearGroup: student.yearGroup,
      category: tpl.category,
      severity: tpl.severity,
      summary: tpl.summary,
      status: tpl.status,
      recordedByName: teacher.fullName,
      createdAtUtc: createdIso,
      updatedAtUtc: createdIso,
    };
    incidents.push(incident);

    if (i === 0 || i === 6 || i === 8) {
      auditEvents.push({
        id: `66666666-6666-6666-6666-0000000000${String(i).padStart(2, '0')}`,
        schoolId: incident.schoolId,
        schoolName: incident.schoolName,
        actorEmail: teacher.email,
        action: 'BehaviourIncident.Created',
        entityType: 'BehaviourIncident',
        entityId: incident.id,
        detailsJson: JSON.stringify({
          student: student.fullName,
          category: incident.category,
          severity: incident.severity,
          status: incident.status,
        }),
        occurredAtUtc: createdIso,
      });
    } else if (i === 2 || i === 5) {
      const adminEmail =
        incident.schoolId === OAKWOOD_ID ? 'admin@oakwood.tvat.org.uk' : 'admin@brampton.tvat.org.uk';
      auditEvents.push({
        id: `66666666-6666-6666-6666-0000000001${String(i).padStart(2, '0')}`,
        schoolId: incident.schoolId,
        schoolName: incident.schoolName,
        actorEmail: adminEmail,
        action: 'BehaviourIncident.Updated',
        entityType: 'BehaviourIncident',
        entityId: incident.id,
        detailsJson: JSON.stringify({
          student: student.fullName,
          previousStatus: 'Open',
          newStatus: incident.status,
          previousSeverity: incident.severity,
          newSeverity: incident.severity,
        }),
        occurredAtUtc: new Date(createdMs + 7_200_000).toISOString(),
      });
    }
  }

  const latestDay = schoolDays[schoolDays.length - 1];
  const previousDay = schoolDays[schoolDays.length - 2];

  auditEvents.push(
    {
      id: '66666666-6666-6666-6666-000000000901',
      schoolId: OAKWOOD_ID,
      schoolName: 'Oakwood Academy',
      actorEmail: 'admin@oakwood.tvat.org.uk',
      action: 'AttendanceRegister.Amended',
      entityType: 'AttendanceMark',
      entityId: `${CLASSES[0].id}:${latestDay}:AM`,
      detailsJson: JSON.stringify({
        className: '9A Maths',
        date: latestDay,
        session: 'AM',
        created: 0,
        updated: 1,
        unchanged: 15,
        amendedMarks: [{ student: students[2].fullName, previousCode: 'N', newCode: 'I' }],
      }),
      occurredAtUtc: new Date(now - 35 * 60_000).toISOString(),
    },
    {
      id: '66666666-6666-6666-6666-000000000902',
      schoolId: BRAMPTON_ID,
      schoolName: 'Brampton High',
      actorEmail: 'j.okafor@brampton.tvat.org.uk',
      action: 'AttendanceRegister.Saved',
      entityType: 'AttendanceMark',
      entityId: `${CLASSES[3].id}:${latestDay}:AM`,
      detailsJson: JSON.stringify({
        className: '9A Science',
        date: latestDay,
        session: 'AM',
        created: 16,
        updated: 0,
        unchanged: 0,
      }),
      occurredAtUtc: new Date(now - 2 * 3_600_000).toISOString(),
    },
    {
      id: '66666666-6666-6666-6666-000000000903',
      schoolId: RIVERSIDE_ID,
      schoolName: 'Riverside College',
      actorEmail: 'r.bhatia@riverside.tvat.org.uk',
      action: 'AttendanceRegister.Saved',
      entityType: 'AttendanceMark',
      entityId: `${CLASSES[5].id}:${latestDay}:PM`,
      detailsJson: JSON.stringify({
        className: '7A Tutor',
        date: latestDay,
        session: 'PM',
        created: 16,
        updated: 0,
        unchanged: 0,
      }),
      occurredAtUtc: new Date(now - 3 * 3_600_000).toISOString(),
    },
    {
      id: '66666666-6666-6666-6666-000000000904',
      schoolId: BRAMPTON_ID,
      schoolName: 'Brampton High',
      actorEmail: 'admin@brampton.tvat.org.uk',
      action: 'AttendanceRegister.Amended',
      entityType: 'AttendanceMark',
      entityId: `${CLASSES[4].id}:${previousDay}:AM`,
      detailsJson: JSON.stringify({
        className: '11B History',
        date: previousDay,
        session: 'AM',
        created: 0,
        updated: 1,
        unchanged: 15,
        amendedMarks: [{ student: students[65].fullName, previousCode: 'O', newCode: 'M' }],
      }),
      occurredAtUtc: new Date(now - 25 * 3_600_000).toISOString(),
    },
  );

  return { students, marks, incidents, auditEvents };
}

const state = createInitialState();

function userFromToken(token: string): StoredUser {
  const email = token.replace(/^demo:/, '');
  const user = USERS.find((u) => u.email === email);
  if (!user) throw new ApiError(401, 'Session expired. Please sign in again.');
  return user;
}

function resolveSchoolScope(user: StoredUser, requestedSchoolId?: string): string | null {
  if (user.role === 'TrustAdmin') return requestedSchoolId || null;
  if (requestedSchoolId && requestedSchoolId !== user.schoolId) {
    throw new ApiError(403, 'Access denied to the requested school.');
  }
  return user.schoolId;
}

function canAccessClass(user: StoredUser, cls: ClassGroup): boolean {
  if (user.role === 'TrustAdmin') return true;
  if (user.role === 'SchoolAdmin') return user.schoolId === cls.schoolId;
  return user.schoolId === cls.schoolId && cls.teacherId === user.id;
}

function canAccessStudent(user: StoredUser, student: Student): boolean {
  const cls = CLASSES.find((c) => c.id === student.classGroupId);
  return cls ? canAccessClass(user, cls) : false;
}

function toProfile(u: StoredUser): UserProfile {
  return {
    id: u.id,
    email: u.email,
    fullName: u.fullName,
    role: u.role as UserRole,
    schoolId: u.schoolId,
    schoolName: u.schoolName,
  };
}

export const demoApi = {
  getDemoAccounts: async (): Promise<DemoAccount[]> => [
    { email: 'trust.admin@tvat.org.uk', fullName: 'Eleanor Shaw', role: 'TrustAdmin', scopeLabel: 'All 3 schools (Trust-wide)' },
    { email: 'admin@oakwood.tvat.org.uk', fullName: 'David Patel', role: 'SchoolAdmin', scopeLabel: 'Oakwood Academy only' },
    { email: 's.clarke@oakwood.tvat.org.uk', fullName: 'Sarah Clarke', role: 'Teacher', scopeLabel: 'Oakwood — 9A & 10B Maths only' },
  ],

  login: async (email: string, password: string): Promise<LoginResponse> => {
    const normalized = email.trim().toLowerCase();
    const user = USERS.find((u) => u.email.toLowerCase() === normalized);
    if (!user || user.password !== password) {
      throw new ApiError(401, 'Invalid email address or password.');
    }
    return {
      accessToken: `demo:${user.email}`,
      expiresAtUtc: new Date(Date.now() + 8 * 3_600_000).toISOString(),
      user: toProfile(user),
    };
  },

  me: async (token: string): Promise<UserProfile> => toProfile(userFromToken(token)),

  getAttendanceCodes: async (token: string): Promise<AttendanceCodeDefinition[]> => {
    userFromToken(token);
    return ATTENDANCE_CODES;
  },

  getSchools: async (token: string): Promise<School[]> => {
    const user = userFromToken(token);
    return user.role === 'TrustAdmin'
      ? [...SCHOOLS].sort((a, b) => a.name.localeCompare(b.name))
      : SCHOOLS.filter((s) => s.id === user.schoolId);
  },

  getClasses: async (token: string, schoolId?: string): Promise<ClassGroup[]> => {
    const user = userFromToken(token);
    const scope = resolveSchoolScope(user, schoolId);
    return CLASSES.filter((c) => {
      if (scope && c.schoolId !== scope) return false;
      if (user.role === 'Teacher' && c.teacherId !== user.id) return false;
      return true;
    }).sort((a, b) => a.schoolName.localeCompare(b.schoolName) || a.yearGroup - b.yearGroup || a.name.localeCompare(b.name));
  },

  getStudents: async (
    token: string,
    params?: { schoolId?: string; classGroupId?: string; search?: string },
  ): Promise<Student[]> => {
    const user = userFromToken(token);
    const scope = resolveSchoolScope(user, params?.schoolId);
    const term = params?.search?.trim().toLowerCase() ?? '';
    return state.students
      .filter((s) => {
        if (scope && s.schoolId !== scope) return false;
        if (!canAccessStudent(user, s)) return false;
        if (params?.classGroupId && s.classGroupId !== params.classGroupId) return false;
        if (term && !s.fullName.toLowerCase().includes(term) && !s.upn.toLowerCase().includes(term)) return false;
        return true;
      })
      .sort((a, b) => a.schoolName.localeCompare(b.schoolName) || a.lastName.localeCompare(b.lastName));
  },

  getRegister: async (
    token: string,
    classGroupId: string,
    date: string,
    session: AttendanceSession,
  ): Promise<RegisterResponse> => {
    const user = userFromToken(token);
    const cls = CLASSES.find((c) => c.id === classGroupId);
    if (!cls) throw new ApiError(404, 'Class not found.');
    if (!canAccessClass(user, cls)) throw new ApiError(403, 'Access denied to this class.');

    const roster = state.students
      .filter((s) => s.classGroupId === classGroupId)
      .sort((a, b) => a.lastName.localeCompare(b.lastName) || a.firstName.localeCompare(b.firstName));

    const students = roster.map((s) => {
      const m = state.marks.get(`${s.id}|${date}|${session}`);
      return {
        studentId: s.id,
        upn: s.upn,
        fullName: s.fullName,
        yearGroup: s.yearGroup,
        code: m?.code ?? null,
        note: m?.note ?? null,
        updatedAtUtc: m?.updatedAtUtc ?? null,
      };
    });

    return {
      classGroupId: cls.id,
      className: cls.name,
      schoolId: cls.schoolId,
      schoolName: cls.schoolName,
      date,
      session,
      markedCount: students.filter((r) => r.code !== null).length,
      totalStudents: students.length,
      students,
    };
  },

  saveRegister: async (
    token: string,
    payload: {
      classGroupId: string;
      date: string;
      session: AttendanceSession;
      marks: Array<{ studentId: string; code: string; note: string | null }>;
    },
  ): Promise<SaveRegisterResponse> => {
    const user = userFromToken(token);
    const cls = CLASSES.find((c) => c.id === payload.classGroupId);
    if (!cls) throw new ApiError(404, 'Class not found.');
    if (!canAccessClass(user, cls)) throw new ApiError(403, 'Access denied to this class.');

    const nowIso = new Date().toISOString();
    let createdCount = 0;
    let updatedCount = 0;
    let unchangedCount = 0;
    const amendedMarks: Array<{
      studentId: string;
      student: string;
      previousCode: string;
      newCode: string;
      previousNote: string | null;
      newNote: string | null;
    }> = [];

    for (const input of payload.marks) {
      const student = state.students.find((s) => s.id === input.studentId && s.classGroupId === cls.id);
      if (!student) throw new ApiError(400, 'Student does not belong to this class.');
      const codeDef = ATTENDANCE_CODES.find((c) => c.code === input.code.trim());
      if (!codeDef || (codeDef.sessionOnly && codeDef.sessionOnly !== payload.session)) {
        throw new ApiError(400, `Code '${input.code}' is invalid for session ${payload.session}.`);
      }

      const key = `${student.id}|${payload.date}|${payload.session}`;
      const existing = state.marks.get(key);
      const normalizedNote = input.note?.trim() || null;

      if (existing) {
        if (existing.code === codeDef.code && existing.note === normalizedNote) {
          unchangedCount++;
          continue;
        }
        amendedMarks.push({
          studentId: student.id,
          student: student.fullName,
          previousCode: existing.code,
          newCode: codeDef.code,
          previousNote: existing.note,
          newNote: normalizedNote,
        });
        existing.code = codeDef.code;
        existing.note = normalizedNote;
        existing.updatedAtUtc = nowIso;
        updatedCount++;
      } else {
        state.marks.set(key, {
          schoolId: cls.schoolId,
          studentId: student.id,
          classGroupId: cls.id,
          date: payload.date,
          session: payload.session,
          code: codeDef.code,
          note: normalizedNote,
          updatedAtUtc: nowIso,
        });
        createdCount++;
      }
    }

    if (createdCount > 0 || updatedCount > 0) {
      state.auditEvents.unshift({
        id: crypto.randomUUID(),
        schoolId: cls.schoolId,
        schoolName: cls.schoolName,
        actorEmail: user.email,
        action: updatedCount > 0 ? 'AttendanceRegister.Amended' : 'AttendanceRegister.Saved',
        entityType: 'AttendanceMark',
        entityId: `${cls.id}:${payload.date}:${payload.session}`,
        detailsJson: JSON.stringify({
          className: cls.name,
          date: payload.date,
          session: payload.session,
          created: createdCount,
          updated: updatedCount,
          unchanged: unchangedCount,
          amendedMarks,
        }),
        occurredAtUtc: nowIso,
      });
    }

    return { createdCount, updatedCount, unchangedCount, savedAtUtc: nowIso };
  },

  getIncidents: async (
    token: string,
    params?: { schoolId?: string; category?: string; status?: string; search?: string },
  ): Promise<BehaviourIncident[]> => {
    const user = userFromToken(token);
    const scope = resolveSchoolScope(user, params?.schoolId);
    const term = params?.search?.trim().toLowerCase() ?? '';

    return state.incidents
      .filter((b) => {
        if (scope && b.schoolId !== scope) return false;
        const student = state.students.find((s) => s.id === b.studentId);
        if (!student || !canAccessStudent(user, student)) return false;
        if (params?.category && b.category !== params.category) return false;
        if (params?.status && b.status !== params.status) return false;
        if (
          term &&
          !b.studentName.toLowerCase().includes(term) &&
          !b.studentUpn.toLowerCase().includes(term) &&
          !b.summary.toLowerCase().includes(term)
        ) {
          return false;
        }
        return true;
      })
      .sort((a, b) => b.createdAtUtc.localeCompare(a.createdAtUtc));
  },

  createIncident: async (
    token: string,
    payload: { studentId: string; category: IncidentCategory; severity: IncidentSeverity; summary: string },
  ): Promise<BehaviourIncident> => {
    const user = userFromToken(token);
    const trimmed = payload.summary.trim();
    if (trimmed.length < 5 || trimmed.length > 600) {
      throw new ApiError(400, 'Summary must be between 5 and 600 characters.');
    }
    const student = state.students.find((s) => s.id === payload.studentId);
    if (!student) throw new ApiError(404, 'Student not found.');
    if (!canAccessStudent(user, student)) throw new ApiError(403, 'Access denied to this pupil.');

    const nowIso = new Date().toISOString();
    const created: BehaviourIncident = {
      id: crypto.randomUUID(),
      schoolId: student.schoolId,
      schoolName: student.schoolName,
      studentId: student.id,
      studentName: student.fullName,
      studentUpn: student.upn,
      className: student.className,
      yearGroup: student.yearGroup,
      category: payload.category,
      severity: payload.severity,
      summary: trimmed,
      status: payload.category === 'Positive' ? 'Resolved' : 'Open',
      recordedByName: user.fullName,
      createdAtUtc: nowIso,
      updatedAtUtc: nowIso,
    };

    state.incidents.unshift(created);
    state.auditEvents.unshift({
      id: crypto.randomUUID(),
      schoolId: created.schoolId,
      schoolName: created.schoolName,
      actorEmail: user.email,
      action: 'BehaviourIncident.Created',
      entityType: 'BehaviourIncident',
      entityId: created.id,
      detailsJson: JSON.stringify({
        student: student.fullName,
        category: created.category,
        severity: created.severity,
        status: created.status,
      }),
      occurredAtUtc: nowIso,
    });

    return created;
  },

  updateIncident: async (
    token: string,
    id: string,
    payload: { severity?: IncidentSeverity; summary?: string; status?: IncidentStatus },
  ): Promise<BehaviourIncident> => {
    const user = userFromToken(token);
    const incident = state.incidents.find((b) => b.id === id);
    if (!incident) throw new ApiError(404, 'Incident not found.');
    const student = state.students.find((s) => s.id === incident.studentId);
    if (!student || !canAccessStudent(user, student)) throw new ApiError(403, 'Access denied.');

    const prevStatus = incident.status;
    const prevSeverity = incident.severity;
    const prevSummary = incident.summary;

    if (payload.summary !== undefined) {
      const trimmed = payload.summary.trim();
      if (trimmed.length < 5 || trimmed.length > 600) {
        throw new ApiError(400, 'Summary must be between 5 and 600 characters.');
      }
      incident.summary = trimmed;
    }
    if (payload.severity !== undefined) incident.severity = payload.severity;
    if (payload.status !== undefined) incident.status = payload.status;

    const changed =
      incident.status !== prevStatus ||
      incident.severity !== prevSeverity ||
      incident.summary !== prevSummary;

    if (changed) {
      const nowIso = new Date().toISOString();
      incident.updatedAtUtc = nowIso;
      state.auditEvents.unshift({
        id: crypto.randomUUID(),
        schoolId: incident.schoolId,
        schoolName: incident.schoolName,
        actorEmail: user.email,
        action: 'BehaviourIncident.Updated',
        entityType: 'BehaviourIncident',
        entityId: incident.id,
        detailsJson: JSON.stringify({
          student: incident.studentName,
          previousStatus: prevStatus,
          newStatus: incident.status,
          previousSeverity: prevSeverity,
          newSeverity: incident.severity,
          summaryChanged: incident.summary !== prevSummary,
        }),
        occurredAtUtc: nowIso,
      });
    }

    return { ...incident };
  },

  deleteIncident: async (token: string, id: string): Promise<void> => {
    const user = userFromToken(token);
    const idx = state.incidents.findIndex((b) => b.id === id);
    if (idx === -1) throw new ApiError(404, 'Incident not found.');
    const incident = state.incidents[idx];
    if (user.role === 'Teacher' || (user.role === 'SchoolAdmin' && user.schoolId !== incident.schoolId)) {
      throw new ApiError(403, 'Only school or trust administrators can delete incidents.');
    }

    state.incidents.splice(idx, 1);
    state.auditEvents.unshift({
      id: crypto.randomUUID(),
      schoolId: incident.schoolId,
      schoolName: incident.schoolName,
      actorEmail: user.email,
      action: 'BehaviourIncident.Deleted',
      entityType: 'BehaviourIncident',
      entityId: incident.id,
      detailsJson: JSON.stringify({
        student: incident.studentName,
        category: incident.category,
        summary: incident.summary,
      }),
      occurredAtUtc: new Date().toISOString(),
    });
  },

  getAnalyticsSummary: async (token: string, schoolId?: string): Promise<AnalyticsSummary> => {
    const user = userFromToken(token);
    const scope = resolveSchoolScope(user, schoolId);

    const visibleStudents = state.students.filter((s) => {
      if (scope && s.schoolId !== scope) return false;
      return canAccessStudent(user, s);
    });
    const visibleStudentIds = new Set(visibleStudents.map((s) => s.id));

    const perStudent = new Map<string, { present: number; total: number }>();
    const perWeek = new Map<string, { present: number; total: number }>();
    const perSchoolStudent = new Map<string, Map<string, { present: number; total: number }>>();

    for (const m of state.marks.values()) {
      const isPresent = PRESENT_CODES.has(m.code) ? 1 : 0;

      if (user.role === 'TrustAdmin') {
        let map = perSchoolStudent.get(m.schoolId);
        if (!map) {
          map = new Map();
          perSchoolStudent.set(m.schoolId, map);
        }
        const curr = map.get(m.studentId) ?? { present: 0, total: 0 };
        curr.present += isPresent;
        curr.total += 1;
        map.set(m.studentId, curr);
      }

      if (!visibleStudentIds.has(m.studentId)) continue;

      const sCurr = perStudent.get(m.studentId) ?? { present: 0, total: 0 };
      sCurr.present += isPresent;
      sCurr.total += 1;
      perStudent.set(m.studentId, sCurr);

      const wk = getMondayIso(m.date);
      const wCurr = perWeek.get(wk) ?? { present: 0, total: 0 };
      wCurr.present += isPresent;
      wCurr.total += 1;
      perWeek.set(wk, wCurr);
    }

    let totalSessions = 0;
    let totalPresent = 0;
    const persistentAbsenceAlerts: PersistentAbsenceStudent[] = [];

    for (const s of visibleStudents) {
      const counts = perStudent.get(s.id) ?? { present: 0, total: 0 };
      totalSessions += counts.total;
      totalPresent += counts.present;
      if (isPersistentAbsence(counts.present, counts.total)) {
        persistentAbsenceAlerts.push({
          studentId: s.id,
          studentName: s.fullName,
          upn: s.upn,
          schoolId: s.schoolId,
          schoolName: s.schoolName,
          className: s.className,
          yearGroup: s.yearGroup,
          presentSessions: counts.present,
          totalSessions: counts.total,
          attendanceRate: Math.round((counts.present / counts.total) * 1000) / 10,
        });
      }
    }

    persistentAbsenceAlerts.sort(
      (a, b) => a.presentSessions / a.totalSessions - b.presentSessions / b.totalSessions || a.studentName.localeCompare(b.studentName),
    );

    const weeklyTrend: WeeklyAttendancePoint[] = [...perWeek.entries()]
      .sort(([a], [b]) => a.localeCompare(b))
      .slice(-6)
      .map(([weekStart, c]) => ({
        weekStart,
        label: formatWeekLabel(weekStart),
        attendanceRate: c.total === 0 ? 100 : Math.round((c.present / c.total) * 1000) / 10,
        presentSessions: c.present,
        totalSessions: c.total,
      }));

    const scopedIncidents = state.incidents.filter((b) => visibleStudentIds.has(b.studentId));
    const openIncidentsCount = scopedIncidents.filter((b) => b.status !== 'Resolved').length;
    const safeguardingOpenCount = scopedIncidents.filter(
      (b) => b.category === 'Safeguarding' && b.status !== 'Resolved',
    ).length;

    const schoolComparisons: SchoolComparison[] = [];
    if (user.role === 'TrustAdmin') {
      for (const school of [...SCHOOLS].sort((a, b) => a.name.localeCompare(b.name))) {
        const sMap = perSchoolStudent.get(school.id) ?? new Map();
        let sTotal = 0;
        let sPresent = 0;
        let sPa = 0;
        for (const c of sMap.values()) {
          sTotal += c.total;
          sPresent += c.present;
          if (isPersistentAbsence(c.present, c.total)) sPa++;
        }
        const sOpen = state.incidents.filter((b) => b.schoolId === school.id && b.status !== 'Resolved').length;
        schoolComparisons.push({
          schoolId: school.id,
          schoolName: school.name,
          town: school.town,
          studentCount: state.students.filter((s) => s.schoolId === school.id).length,
          attendanceRate: sTotal === 0 ? 100 : Math.round((sPresent / sTotal) * 1000) / 10,
          persistentAbsenceCount: sPa,
          openIncidentsCount: sOpen,
        });
      }
    }

    const scopeLabel =
      user.role === 'Teacher'
        ? 'My Assigned Classes'
        : scope
          ? (SCHOOLS.find((s) => s.id === scope)?.name ?? 'School')
          : 'Thames Valley Academies Trust (All Schools)';

    return {
      scopeLabel,
      totalStudents: visibleStudents.length,
      overallAttendanceRate: totalSessions === 0 ? 100 : Math.round((totalPresent / totalSessions) * 1000) / 10,
      totalSessionsRecorded: totalSessions,
      persistentAbsenceCount: persistentAbsenceAlerts.length,
      openIncidentsCount,
      safeguardingOpenCount,
      weeklyTrend,
      persistentAbsenceAlerts,
      schoolComparisons,
    };
  },

  getAuditEvents: async (token: string, schoolId?: string, limit = 30): Promise<AuditEvent[]> => {
    const user = userFromToken(token);
    if (user.role === 'Teacher') throw new ApiError(403, 'Audit trail is restricted to administrators.');
    const scope = resolveSchoolScope(user, schoolId);
    return state.auditEvents
      .filter((e) => !scope || e.schoolId === scope)
      .sort((a, b) => b.occurredAtUtc.localeCompare(a.occurredAtUtc))
      .slice(0, limit);
  },
};
