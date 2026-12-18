import { useEffect, useState } from 'react';
import { api, ApiError } from '../api';
import type { AuditEvent } from '../types';

interface AuditViewProps {
  token: string;
  selectedSchoolId: string;
}

const ACTION_META: Record<string, { label: string; badgeClass: string }> = {
  'AttendanceRegister.Saved': { label: 'Register Saved', badgeClass: 'badge-teal' },
  'AttendanceRegister.Amended': { label: 'Register Amended', badgeClass: 'badge-amber' },
  'BehaviourIncident.Created': { label: 'Incident Logged', badgeClass: 'badge-blue' },
  'BehaviourIncident.Updated': { label: 'Incident Updated', badgeClass: 'badge-slate' },
  'BehaviourIncident.Deleted': { label: 'Incident Deleted', badgeClass: 'badge-rose' },
};

function formatAuditDetails(action: string, detailsJson: string): string {
  try {
    const data = JSON.parse(detailsJson) as Record<string, unknown>;

    if (action === 'AttendanceRegister.Saved') {
      const cls = String(data.className ?? 'Class');
      const session = String(data.session ?? '');
      const date = String(data.date ?? '');
      const created = Number(data.created ?? 0);
      return `${cls} (${date} ${session}) — ${created} marks saved`;
    }

    if (action === 'AttendanceRegister.Amended') {
      const cls = String(data.className ?? 'Class');
      const session = String(data.session ?? '');
      const date = String(data.date ?? '');
      const updated = Number(data.updated ?? 0);
      const amended = Array.isArray(data.amendedMarks)
        ? (data.amendedMarks as Array<{
            student?: string;
            previousCode?: string;
            newCode?: string;
            previousNote?: string | null;
            newNote?: string | null;
          }>)
        : [];
      const first = amended[0];
      if (first) {
        const who = first.student ? `${first.student}: ` : '';
        const extra = amended.length > 1 ? ` (+${amended.length - 1} more)` : '';
        if (first.previousCode && first.newCode && first.previousCode !== first.newCode) {
          return `${cls} (${date} ${session}) — ${who}${first.previousCode} → ${first.newCode}${extra}`;
        }
        return `${cls} (${date} ${session}) — ${who}note updated${extra}`;
      }
      return `${cls} (${date} ${session}) — ${updated} mark${updated === 1 ? '' : 's'} amended`;
    }

    if (action === 'BehaviourIncident.Created') {
      const student = String(data.student ?? 'Pupil');
      const cat = String(data.category ?? '');
      const sev = String(data.severity ?? '');
      const status = String(data.status ?? '');
      return `${student} · ${cat} (${sev}) → ${status}`;
    }

    if (action === 'BehaviourIncident.Updated') {
      const student = String(data.student ?? 'Pupil');
      const prev = String(data.previousStatus ?? '');
      const next = String(data.newStatus ?? '');
      const prevSev = String(data.previousSeverity ?? '');
      const nextSev = String(data.newSeverity ?? '');
      const parts: string[] = [];
      if (prev && next && prev !== next) parts.push(`Status ${prev} → ${next}`);
      if (prevSev && nextSev && prevSev !== nextSev) parts.push(`Severity ${prevSev} → ${nextSev}`);
      if (data.summaryChanged === true) parts.push('Summary edited');
      return `${student} · ${parts.length > 0 ? parts.join(', ') : 'Record updated'}`;
    }

    if (action === 'BehaviourIncident.Deleted') {
      const student = String(data.student ?? 'Pupil');
      const cat = String(data.category ?? '');
      return `${student} · ${cat} record removed`;
    }
  } catch {
    // Fall back to raw payload if not JSON
  }

  return detailsJson;
}

export function AuditView({ token, selectedSchoolId }: AuditViewProps) {
  const [events, setEvents] = useState<AuditEvent[]>([]);
  const [showRawJson, setShowRawJson] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    setError(null);

    api
      .getAuditEvents(token, selectedSchoolId || undefined, 40)
      .then((data) => {
        if (!cancelled) setEvents(data);
      })
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.message : 'Failed to load audit events.');
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [token, selectedSchoolId]);

  return (
    <section className="card">
      <div className="card-header">
        <div>
          <h3>Immutable Audit Trail</h3>
          <p className="card-subtitle">
            Every register amendment and behaviour mutation is recorded atomically alongside the
            database transaction
          </p>
        </div>

        <div className="inline-actions" style={{ alignItems: 'center' }}>
          <button
            type="button"
            className="btn btn-secondary btn-sm"
            aria-pressed={showRawJson}
            onClick={() => setShowRawJson((prev) => !prev)}
          >
            {showRawJson ? 'Show readable summary' : 'Show raw JSON'}
          </button>
          <span className="badge badge-slate tabular">{events.length} recent events</span>
        </div>
      </div>

      {error && (
        <div role="alert" className="banner banner-error">
          {error}
        </div>
      )}

      {loading ? (
        <p style={{ color: 'var(--text-secondary)' }}>Loading audit trail…</p>
      ) : (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Timestamp (UTC)</th>
                <th>Actor</th>
                <th>Action</th>
                <th>School</th>
                <th>Details</th>
              </tr>
            </thead>
            <tbody>
              {events.map((ev) => {
                const meta = ACTION_META[ev.action] ?? {
                  label: ev.action,
                  badgeClass: 'badge-slate',
                };
                return (
                  <tr key={ev.id}>
                    <td className="tabular nowrap" style={{ fontSize: '0.82rem' }}>
                      {new Date(ev.occurredAtUtc).toLocaleString('en-GB', { timeZone: 'UTC' })}
                    </td>
                    <td className="nowrap" style={{ fontSize: '0.86rem' }}>
                      {ev.actorEmail}
                    </td>
                    <td className="nowrap">
                      <span className={`badge ${meta.badgeClass}`} title={ev.action}>
                        {meta.label}
                      </span>
                    </td>
                    <td className="nowrap">{ev.schoolName ?? 'Trust-wide'}</td>
                    <td className={showRawJson ? 'code-json' : 'audit-detail'}>
                      {showRawJson ? ev.detailsJson : formatAuditDetails(ev.action, ev.detailsJson)}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
