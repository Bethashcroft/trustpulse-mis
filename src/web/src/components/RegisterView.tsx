import { useEffect, useMemo, useState } from 'react';
import { api, ApiError } from '../api';
import type {
  AttendanceCodeDefinition,
  AttendanceSession,
  ClassGroup,
  RegisterResponse,
} from '../types';

interface RegisterViewProps {
  token: string;
  selectedSchoolId: string;
}

interface DraftMark {
  code: string;
  note: string;
}

function getLatestWeekdayIso(): string {
  const date = new Date();
  while (date.getUTCDay() === 0 || date.getUTCDay() === 6) {
    date.setUTCDate(date.getUTCDate() - 1);
  }
  return date.toISOString().slice(0, 10);
}

export function RegisterView({ token, selectedSchoolId }: RegisterViewProps) {
  const [classes, setClasses] = useState<ClassGroup[]>([]);
  const [codes, setCodes] = useState<AttendanceCodeDefinition[]>([]);
  const [classGroupId, setClassGroupId] = useState('');
  const [date, setDate] = useState(getLatestWeekdayIso);
  const [session, setSession] = useState<AttendanceSession>('AM');
  const [register, setRegister] = useState<RegisterResponse | null>(null);
  const [drafts, setDrafts] = useState<Record<string, DraftMark>>({});
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    setError(null);

    Promise.all([
      api.getClasses(token, selectedSchoolId || undefined),
      api.getAttendanceCodes(token),
    ])
      .then(([clsList, codeList]) => {
        if (cancelled) return;
        setClasses(clsList);
        setCodes(codeList);
        setClassGroupId((prev) =>
          clsList.some((c) => c.id === prev) ? prev : (clsList[0]?.id ?? ''),
        );
      })
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.message : 'Failed to load class list.');
        }
      });

    return () => {
      cancelled = true;
    };
  }, [token, selectedSchoolId]);

  useEffect(() => {
    if (!classGroupId || !/^\d{4}-\d{2}-\d{2}$/.test(date)) {
      if (!classGroupId) setRegister(null);
      setLoading(false);
      return;
    }

    let cancelled = false;
    setLoading(true);
    setError(null);
    setNotice(null);

    api
      .getRegister(token, classGroupId, date, session)
      .then((data) => {
        if (cancelled) return;
        setRegister(data);
        const initial: Record<string, DraftMark> = {};
        for (const row of data.students) {
          initial[row.studentId] = {
            code: row.code ?? '',
            note: row.note ?? '',
          };
        }
        setDrafts(initial);
      })
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.message : 'Failed to load attendance register.');
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [token, classGroupId, date, session]);

  const sessionCodes = useMemo(
    () => codes.filter((c) => c.sessionOnly === null || c.sessionOnly === session),
    [codes, session],
  );

  const presentCode = session === 'AM' ? '/' : '\\';

  function updateDraft(studentId: string, patch: Partial<DraftMark>) {
    setDrafts((prev) => ({
      ...prev,
      [studentId]: {
        code: prev[studentId]?.code ?? '',
        note: prev[studentId]?.note ?? '',
        ...patch,
      },
    }));
  }

  function markAllPresent() {
    if (!register) return;
    setDrafts((prev) => {
      const next = { ...prev };
      for (const row of register.students) {
        next[row.studentId] = {
          code: presentCode,
          note: prev[row.studentId]?.note ?? '',
        };
      }
      return next;
    });
  }

  async function handleSave() {
    if (!register) return;
    const marks = register.students
      .map((s) => ({
        studentId: s.studentId,
        code: (drafts[s.studentId]?.code ?? '').trim(),
        note: drafts[s.studentId]?.note?.trim() || null,
      }))
      .filter((m) => m.code.length > 0);

    if (marks.length === 0) {
      setError('Select at least one attendance mark before saving.');
      return;
    }

    setSaving(true);
    setError(null);
    setNotice(null);

    try {
      const result = await api.saveRegister(token, {
        classGroupId: register.classGroupId,
        date: register.date,
        session,
        marks,
      });
      setNotice(
        `Register saved (${result.createdCount} created, ${result.updatedCount} updated, ${result.unchangedCount} unchanged). Amendments are logged automatically.`,
      );
      const refreshed = await api.getRegister(token, register.classGroupId, register.date, session);
      setRegister(refreshed);
      const synced: Record<string, DraftMark> = {};
      for (const row of refreshed.students) {
        synced[row.studentId] = {
          code: row.code ?? '',
          note: row.note ?? '',
        };
      }
      setDrafts(synced);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to save attendance register.');
    } finally {
      setSaving(false);
    }
  }

  return (
    <section className="card">
      <div className="card-header">
        <div>
          <h3>Class Attendance Register</h3>
          <p className="card-subtitle">
            Take or amend AM/PM registers using official UK DfE attendance codes
          </p>
        </div>

        <div className="inline-actions">
          <button type="button" className="btn btn-secondary" onClick={markAllPresent} disabled={!register}>
            Mark all present ({presentCode})
          </button>
          <button
            type="button"
            className="btn btn-primary"
            onClick={() => void handleSave()}
            disabled={saving || !register}
          >
            {saving ? 'Saving…' : 'Save Register'}
          </button>
        </div>
      </div>

      <div className="toolbar" style={{ marginBottom: 16 }}>
        <div className="field" style={{ minWidth: 220 }}>
          <label htmlFor="reg-class">Class</label>
          <select
            id="reg-class"
            className="select"
            value={classGroupId}
            onChange={(e) => setClassGroupId(e.target.value)}
          >
            {classes.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name} — {c.schoolName} ({c.teacherName})
              </option>
            ))}
          </select>
        </div>

        <div className="field">
          <label htmlFor="reg-date">Date</label>
          <input
            id="reg-date"
            type="date"
            className="input tabular"
            value={date}
            onChange={(e) => setDate(e.target.value)}
          />
        </div>

        <div className="field">
          <label>Session</label>
          <div className="session-toggle" role="group" aria-label="Attendance session">
            <button
              type="button"
              className={session === 'AM' ? 'active' : ''}
              onClick={() => setSession('AM')}
            >
              AM
            </button>
            <button
              type="button"
              className={session === 'PM' ? 'active' : ''}
              onClick={() => setSession('PM')}
            >
              PM
            </button>
          </div>
        </div>
      </div>

      {error && (
        <div role="alert" className="banner banner-error" style={{ marginBottom: 14 }}>
          {error}
        </div>
      )}

      {notice && (
        <div role="status" className="banner banner-success" style={{ marginBottom: 14 }}>
          {notice}
        </div>
      )}

      {loading ? (
        <p style={{ color: 'var(--text-secondary)' }}>Loading class roster…</p>
      ) : !register ? (
        <p style={{ color: 'var(--text-secondary)' }}>No classes available for this account.</p>
      ) : (
        <>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Pupil</th>
                  <th>UPN</th>
                  <th>DfE Mark ({session})</th>
                  <th>Note</th>
                </tr>
              </thead>
              <tbody>
                {register.students.map((student) => {
                  const draft = drafts[student.studentId] ?? { code: '', note: '' };
                  return (
                    <tr key={student.studentId}>
                      <td>
                        <strong>{student.fullName}</strong>
                        <div style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>
                          Year {student.yearGroup}
                        </div>
                      </td>
                      <td className="tabular" style={{ color: 'var(--text-muted)' }}>
                        {student.upn}
                      </td>
                      <td>
                        <div className="code-group" role="group" aria-label={`Mark for ${student.fullName}`}>
                          {sessionCodes.map((def) => {
                            const selected = draft.code === def.code;
                            const tone =
                              def.code === 'L'
                                ? 'late'
                                : def.countsAsPresent
                                  ? 'present'
                                  : 'absent';
                            return (
                              <button
                                key={def.code}
                                type="button"
                                title={`${def.code}: ${def.label}`}
                                aria-pressed={selected}
                                className={`code-pill ${selected ? `selected ${tone}` : ''}`}
                                onClick={() => updateDraft(student.studentId, { code: def.code })}
                              >
                                {def.code}
                              </button>
                            );
                          })}
                        </div>
                      </td>
                      <td>
                        <input
                          type="text"
                          className="input"
                          style={{ width: '100%', minWidth: 180, padding: '6px 9px' }}
                          placeholder="Optional note…"
                          value={draft.note}
                          onChange={(e) => updateDraft(student.studentId, { note: e.target.value })}
                          aria-label={`Note for ${student.fullName}`}
                        />
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>

          <div className="code-legend">
            {sessionCodes.map((c) => (
              <span key={c.code}>
                <strong>{c.code}</strong> {c.label}
              </span>
            ))}
          </div>
        </>
      )}
    </section>
  );
}
