import { useEffect, useState } from 'react';
import { api, ApiError } from '../api';
import type { AnalyticsSummary, UserProfile } from '../types';

interface DashboardViewProps {
  token: string;
  user: UserProfile;
  selectedSchoolId: string;
}

export function DashboardView({ token, user, selectedSchoolId }: DashboardViewProps) {
  const [summary, setSummary] = useState<AnalyticsSummary | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    setError(null);

    api
      .getAnalyticsSummary(token, selectedSchoolId || undefined)
      .then((data) => {
        if (!cancelled) setSummary(data);
      })
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.message : 'Failed to load analytics summary.');
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [token, selectedSchoolId]);

  if (loading) {
    return <div className="card">Loading attendance and safeguarding analytics…</div>;
  }

  if (error || !summary) {
    return (
      <div role="alert" className="banner banner-error">
        {error ?? 'No analytics data available.'}
      </div>
    );
  }

  const rateClass =
    summary.overallAttendanceRate >= 95
      ? 'good'
      : summary.overallAttendanceRate >= 90
        ? 'warn'
        : 'alert';

  return (
    <>
      <section className="kpi-grid" aria-label="Key metrics">
        <div className="card">
          <div className="kpi-label">Overall Attendance</div>
          <div className={`kpi-value tabular ${rateClass}`}>
            {summary.overallAttendanceRate.toFixed(1)}%
          </div>
          <div className="kpi-note tabular">
            {summary.totalSessionsRecorded.toLocaleString()} AM/PM sessions across{' '}
            {summary.totalStudents} pupils
          </div>
        </div>

        <div className="card">
          <div className="kpi-label">Persistent Absence (&lt;90%)</div>
          <div
            className={`kpi-value tabular ${summary.persistentAbsenceCount > 0 ? 'alert' : 'good'}`}
          >
            {summary.persistentAbsenceCount}
          </div>
          <div className="kpi-note">DfE threshold requiring pastoral follow-up</div>
        </div>

        <div className="card">
          <div className="kpi-label">Open Behaviour Incidents</div>
          <div className={`kpi-value tabular ${summary.openIncidentsCount > 0 ? 'warn' : 'good'}`}>
            {summary.openIncidentsCount}
          </div>
          <div className="kpi-note">Open or under review in current scope</div>
        </div>

        <div className="card">
          <div className="kpi-label">Active Safeguarding</div>
          <div
            className={`kpi-value tabular ${summary.safeguardingOpenCount > 0 ? 'alert' : 'good'}`}
          >
            {summary.safeguardingOpenCount}
          </div>
          <div className="kpi-note">Unresolved safeguarding referrals</div>
        </div>
      </section>

      <section className={user.role === 'TrustAdmin' ? 'two-col' : ''}>
        <div className="card">
          <div className="card-header">
            <div>
              <h3>Weekly Attendance Trend</h3>
              <p className="card-subtitle">
                Last {summary.weeklyTrend.length} school weeks &middot; dashed line shows 90% DfE
                persistent-absence threshold
              </p>
            </div>
          </div>
          <WeeklyTrendChart points={summary.weeklyTrend} />
        </div>

        {user.role === 'TrustAdmin' && summary.schoolComparisons.length > 0 && (
          <div className="card">
            <div className="card-header">
              <div>
                <h3>Trust School Comparison</h3>
                <p className="card-subtitle">Attendance and open pastoral load across all academies</p>
              </div>
            </div>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>School</th>
                    <th>Pupils</th>
                    <th>Attendance</th>
                    <th>&lt;90%</th>
                    <th>Open</th>
                  </tr>
                </thead>
                <tbody>
                  {summary.schoolComparisons.map((school) => (
                    <tr key={school.schoolId}>
                      <td>
                        <strong>{school.schoolName}</strong>
                        <div style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>
                          {school.town}
                        </div>
                      </td>
                      <td className="tabular">{school.studentCount}</td>
                      <td className="tabular">
                        <span
                          className={`badge ${school.attendanceRate >= 94 ? 'badge-teal' : 'badge-amber'}`}
                        >
                          {school.attendanceRate.toFixed(1)}%
                        </span>
                      </td>
                      <td className="tabular">{school.persistentAbsenceCount}</td>
                      <td className="tabular">{school.openIncidentsCount}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </section>

      <section className="card">
        <div className="card-header">
          <div>
            <h3>Persistent Absence Alerts (&lt;90%)</h3>
            <p className="card-subtitle">
              Pupils whose recorded AM/PM attendance sits below the 90% DfE threshold in{' '}
              <strong>{summary.scopeLabel}</strong>
            </p>
          </div>
          <span className="badge badge-rose tabular">
            {summary.persistentAbsenceAlerts.length} flagged
          </span>
        </div>

        {summary.persistentAbsenceAlerts.length === 0 ? (
          <p style={{ color: 'var(--text-secondary)', margin: 0 }}>
            No pupils are currently below 90% attendance in this scope.
          </p>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Pupil</th>
                  <th>UPN</th>
                  <th>School</th>
                  <th>Class</th>
                  <th>Sessions Present</th>
                  <th>Attendance</th>
                </tr>
              </thead>
              <tbody>
                {summary.persistentAbsenceAlerts.map((pupil) => (
                  <tr key={pupil.studentId}>
                    <td>
                      <strong>{pupil.studentName}</strong>
                    </td>
                    <td className="tabular" style={{ color: 'var(--text-muted)' }}>
                      {pupil.upn}
                    </td>
                    <td>{pupil.schoolName}</td>
                    <td>
                      {pupil.className} (Y{pupil.yearGroup})
                    </td>
                    <td className="tabular">
                      {pupil.presentSessions} / {pupil.totalSessions}
                    </td>
                    <td className="tabular">
                      <span className="badge badge-rose">{pupil.attendanceRate.toFixed(1)}%</span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </>
  );
}

function WeeklyTrendChart({ points }: { points: AnalyticsSummary['weeklyTrend'] }) {
  if (points.length === 0) {
    return <p style={{ color: 'var(--text-muted)' }}>No attendance marks recorded yet.</p>;
  }

  const width = 520;
  const height = 210;
  const padLeft = 44;
  const padRight = 20;
  const padTop = 20;
  const padBottom = 34;

  const minY = 80;
  const maxY = 100;

  const plotW = width - padLeft - padRight;
  const plotH = height - padTop - padBottom;

  const xFor = (i: number) =>
    points.length === 1 ? padLeft + plotW / 2 : padLeft + (i / (points.length - 1)) * plotW;

  const yFor = (val: number) => {
    const clamped = Math.max(minY, Math.min(maxY, val));
    return padTop + ((maxY - clamped) / (maxY - minY)) * plotH;
  };

  const pathData = points
    .map((pt, i) => `${i === 0 ? 'M' : 'L'} ${xFor(i).toFixed(1)} ${yFor(pt.attendanceRate).toFixed(1)}`)
    .join(' ');

  const thresholdY = yFor(90);

  return (
    <svg
      viewBox={`0 0 ${width} ${height}`}
      role="img"
      aria-label="Weekly attendance rate trend chart"
      style={{ width: '100%', height: 'auto', display: 'block' }}
    >
      {[80, 85, 90, 95, 100].map((tick) => {
        const y = yFor(tick);
        return (
          <g key={tick}>
            <line
              x1={padLeft}
              y1={y}
              x2={width - padRight}
              y2={y}
              stroke={tick === 90 ? '#be123c' : '#e2e8f0'}
              strokeDasharray={tick === 90 ? '5 4' : undefined}
              strokeWidth={tick === 90 ? 1.5 : 1}
            />
            <text
              x={padLeft - 8}
              y={y + 4}
              textAnchor="end"
              fontSize="11"
              fill={tick === 90 ? '#be123c' : '#64748b'}
            >
              {tick}%
            </text>
          </g>
        );
      })}

      <text
        x={width - padRight}
        y={thresholdY - 5}
        textAnchor="end"
        fontSize="10"
        fontWeight="600"
        fill="#be123c"
      >
        90% PA threshold
      </text>

      <path d={pathData} fill="none" stroke="#0f766e" strokeWidth="3" strokeLinecap="round" />

      {points.map((pt, i) => {
        const cx = xFor(i);
        const cy = yFor(pt.attendanceRate);
        return (
          <g key={pt.weekStart}>
            <circle cx={cx} cy={cy} r="5" fill="#ffffff" stroke="#0f766e" strokeWidth="2.5">
              <title>
                Week of {pt.label}: {pt.attendanceRate.toFixed(1)}% ({pt.presentSessions}/
                {pt.totalSessions})
              </title>
            </circle>
            <text x={cx} y={cy - 10} textAnchor="middle" fontSize="11" fontWeight="600" fill="#0f172a">
              {pt.attendanceRate.toFixed(1)}%
            </text>
            <text x={cx} y={height - 10} textAnchor="middle" fontSize="11" fill="#475569">
              {pt.label}
            </text>
          </g>
        );
      })}
    </svg>
  );
}
