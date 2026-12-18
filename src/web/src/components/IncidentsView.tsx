import { useEffect, useRef, useState, type FormEvent } from 'react';
import { api, ApiError } from '../api';
import type {
  BehaviourIncident,
  IncidentCategory,
  IncidentSeverity,
  IncidentStatus,
  Student,
  UserProfile,
} from '../types';

interface IncidentsViewProps {
  token: string;
  user: UserProfile;
  selectedSchoolId: string;
}

export function IncidentsView({ token, user, selectedSchoolId }: IncidentsViewProps) {
  const [incidents, setIncidents] = useState<BehaviourIncident[]>([]);
  const [students, setStudents] = useState<Student[]>([]);
  const [categoryFilter, setCategoryFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const [showModal, setShowModal] = useState(false);
  const [modalError, setModalError] = useState<string | null>(null);
  const [studentId, setStudentId] = useState('');
  const [category, setCategory] = useState<IncidentCategory>('Disruption');
  const [severity, setSeverity] = useState<IncidentSeverity>('Medium');
  const [summary, setSummary] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const requestSeqRef = useRef(0);
  const canDelete = user.role === 'TrustAdmin' || user.role === 'SchoolAdmin';

  async function loadIncidents() {
    const seq = ++requestSeqRef.current;
    setLoading(true);
    setError(null);
    try {
      const data = await api.getIncidents(token, {
        schoolId: selectedSchoolId || undefined,
        category: categoryFilter || undefined,
        status: statusFilter || undefined,
        search: search.trim() || undefined,
      });
      if (seq === requestSeqRef.current) {
        setIncidents(data);
      }
    } catch (err) {
      if (seq === requestSeqRef.current) {
        setError(err instanceof ApiError ? err.message : 'Failed to load incidents.');
      }
    } finally {
      if (seq === requestSeqRef.current) {
        setLoading(false);
      }
    }
  }

  useEffect(() => {
    void loadIncidents();
  }, [token, selectedSchoolId, categoryFilter, statusFilter]);

  useEffect(() => {
    let cancelled = false;
    api
      .getStudents(token, { schoolId: selectedSchoolId || undefined })
      .then((list) => {
        if (cancelled) return;
        setStudents(list);
        setStudentId((prev) => (list.some((s) => s.id === prev) ? prev : (list[0]?.id ?? '')));
      })
      .catch(() => {
        // handled on create attempt
      });
    return () => {
      cancelled = true;
    };
  }, [token, selectedSchoolId]);

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    setSubmitting(true);
    setModalError(null);
    try {
      const created = await api.createIncident(token, {
        studentId,
        category,
        severity,
        summary,
      });
      setSummary('');
      setShowModal(false);
      setNotice(`Logged ${created.category} record for ${created.studentName}.`);
      await loadIncidents();
    } catch (err) {
      setModalError(err instanceof ApiError ? err.message : 'Failed to create incident.');
    } finally {
      setSubmitting(false);
    }
  }

  async function handleStatusChange(id: string, nextStatus: IncidentStatus) {
    setError(null);
    try {
      const updated = await api.updateIncident(token, id, { status: nextStatus });
      setIncidents((prev) => {
        const mapped = prev.map((item) => (item.id === id ? updated : item));
        return statusFilter ? mapped.filter((item) => item.status === statusFilter) : mapped;
      });
      setNotice(`Updated status for ${updated.studentName} to ${updated.status}.`);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to update incident status.');
    }
  }

  async function handleDelete(incident: BehaviourIncident) {
    setError(null);
    try {
      await api.deleteIncident(token, incident.id);
      setIncidents((prev) => prev.filter((item) => item.id !== incident.id));
      setNotice(`Deleted incident record for ${incident.studentName} (logged in audit trail).`);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to delete incident.');
    }
  }

  return (
    <section className="card">
      <div className="card-header">
        <div>
          <h3>Behaviour &amp; Safeguarding Log</h3>
          <p className="card-subtitle">
            Create, triage, and resolve behaviour or pastoral records within your permitted scope
          </p>
        </div>

        <button
          type="button"
          className="btn btn-primary"
          onClick={() => {
            setModalError(null);
            setShowModal(true);
          }}
        >
          + Log Incident
        </button>
      </div>

      <form
        className="toolbar"
        style={{ marginBottom: 16 }}
        onSubmit={(e) => {
          e.preventDefault();
          void loadIncidents();
        }}
      >
        <div className="field">
          <label htmlFor="inc-cat">Category</label>
          <select
            id="inc-cat"
            className="select"
            value={categoryFilter}
            onChange={(e) => setCategoryFilter(e.target.value)}
          >
            <option value="">All categories</option>
            <option value="Positive">Positive</option>
            <option value="Disruption">Disruption</option>
            <option value="Homework">Homework</option>
            <option value="Safeguarding">Safeguarding</option>
          </select>
        </div>

        <div className="field">
          <label htmlFor="inc-status">Status</label>
          <select
            id="inc-status"
            className="select"
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
          >
            <option value="">All statuses</option>
            <option value="Open">Open</option>
            <option value="Reviewed">Reviewed</option>
            <option value="Resolved">Resolved</option>
          </select>
        </div>

        <div className="field" style={{ flex: 1, minWidth: 200 }}>
          <label htmlFor="inc-search">Search pupil or summary</label>
          <input
            id="inc-search"
            type="search"
            className="input"
            placeholder="Type pupil name or keyword…"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
        </div>

        <button type="submit" className="btn btn-secondary">
          Filter
        </button>
      </form>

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
        <p style={{ color: 'var(--text-secondary)' }}>Loading behaviour log…</p>
      ) : incidents.length === 0 ? (
        <p style={{ color: 'var(--text-secondary)' }}>No incidents match the current filters.</p>
      ) : (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Pupil</th>
                <th>Category</th>
                <th>Summary</th>
                <th>Status</th>
                <th>Recorded</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {incidents.map((inc) => (
                <tr key={inc.id}>
                  <td>
                    <strong>{inc.studentName}</strong>
                    <div style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>
                      {inc.schoolName} &middot; {inc.className}
                    </div>
                  </td>
                  <td>
                    <span className={`badge ${categoryBadge(inc.category)}`}>{inc.category}</span>
                    <div style={{ fontSize: '0.76rem', color: 'var(--text-muted)', marginTop: 4 }}>
                      {inc.severity} severity
                    </div>
                  </td>
                  <td style={{ maxWidth: 360 }}>{inc.summary}</td>
                  <td>
                    <span className={`badge ${statusBadge(inc.status)}`}>{inc.status}</span>
                  </td>
                  <td className="tabular" style={{ fontSize: '0.82rem', color: 'var(--text-secondary)' }}>
                    <div>{new Date(inc.createdAtUtc).toLocaleDateString('en-GB')}</div>
                    <div>{inc.recordedByName}</div>
                  </td>
                  <td>
                    <div className="inline-actions">
                      {inc.status === 'Open' && (
                        <button
                          type="button"
                          className="btn btn-secondary btn-sm"
                          onClick={() => void handleStatusChange(inc.id, 'Reviewed')}
                        >
                          Review
                        </button>
                      )}
                      {inc.status !== 'Resolved' ? (
                        <button
                          type="button"
                          className="btn btn-secondary btn-sm"
                          onClick={() => void handleStatusChange(inc.id, 'Resolved')}
                        >
                          Resolve
                        </button>
                      ) : (
                        <button
                          type="button"
                          className="btn btn-secondary btn-sm"
                          onClick={() => void handleStatusChange(inc.id, 'Open')}
                        >
                          Reopen
                        </button>
                      )}
                      {canDelete && (
                        <button
                          type="button"
                          className="btn btn-danger btn-sm"
                          onClick={() => void handleDelete(inc)}
                        >
                          Delete
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {showModal && (
        <div className="modal-backdrop" role="dialog" aria-modal="true" aria-labelledby="log-inc-title">
          <div className="modal">
            <h3 id="log-inc-title" style={{ marginTop: 0 }}>
              Log Behaviour or Pastoral Record
            </h3>

            {modalError && (
              <div role="alert" className="banner banner-error" style={{ marginBottom: 14 }}>
                {modalError}
              </div>
            )}

            <form onSubmit={handleCreate}>
              <div className="field">
                <label htmlFor="modal-student">Pupil</label>
                <select
                  id="modal-student"
                  className="select"
                  value={studentId}
                  onChange={(e) => setStudentId(e.target.value)}
                  required
                >
                  {students.map((s) => (
                    <option key={s.id} value={s.id}>
                      {s.fullName} — {s.className} ({s.schoolName})
                    </option>
                  ))}
                </select>
              </div>

              <div className="two-col" style={{ gap: 12 }}>
                <div className="field">
                  <label htmlFor="modal-category">Category</label>
                  <select
                    id="modal-category"
                    className="select"
                    value={category}
                    onChange={(e) => setCategory(e.target.value as IncidentCategory)}
                  >
                    <option value="Positive">Positive</option>
                    <option value="Disruption">Disruption</option>
                    <option value="Homework">Homework</option>
                    <option value="Safeguarding">Safeguarding</option>
                  </select>
                </div>

                <div className="field">
                  <label htmlFor="modal-severity">Severity</label>
                  <select
                    id="modal-severity"
                    className="select"
                    value={severity}
                    onChange={(e) => setSeverity(e.target.value as IncidentSeverity)}
                  >
                    <option value="Low">Low</option>
                    <option value="Medium">Medium</option>
                    <option value="High">High</option>
                  </select>
                </div>
              </div>

              <div className="field">
                <label htmlFor="modal-summary">Summary</label>
                <textarea
                  id="modal-summary"
                  className="textarea"
                  rows={4}
                  minLength={5}
                  maxLength={600}
                  required
                  placeholder="Describe the incident or commendation clearly and objectively…"
                  value={summary}
                  onChange={(e) => setSummary(e.target.value)}
                />
              </div>

              <div className="modal-actions">
                <button
                  type="button"
                  className="btn btn-secondary"
                  onClick={() => setShowModal(false)}
                >
                  Cancel
                </button>
                <button type="submit" className="btn btn-primary" disabled={submitting}>
                  {submitting ? 'Saving…' : 'Save Record'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </section>
  );
}

function categoryBadge(cat: IncidentCategory): string {
  switch (cat) {
    case 'Positive':
      return 'badge-teal';
    case 'Safeguarding':
      return 'badge-rose';
    case 'Disruption':
      return 'badge-amber';
    default:
      return 'badge-blue';
  }
}

function statusBadge(status: IncidentStatus): string {
  switch (status) {
    case 'Resolved':
      return 'badge-teal';
    case 'Reviewed':
      return 'badge-blue';
    default:
      return 'badge-amber';
  }
}
