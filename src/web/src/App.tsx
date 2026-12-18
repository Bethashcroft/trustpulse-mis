import { useEffect, useState } from 'react';
import { api, IS_DEMO_MODE, setUnauthorizedHandler } from './api';
import { AuditView } from './components/AuditView';
import { DashboardView } from './components/DashboardView';
import { IncidentsView } from './components/IncidentsView';
import { LoginView } from './components/LoginView';
import { RegisterView } from './components/RegisterView';
import type { LoginResponse, School, UserProfile } from './types';

type Tab = 'dashboard' | 'registers' | 'incidents' | 'audit';

const STORAGE_KEY = 'trustpulse_auth';

interface StoredAuth {
  token: string;
  user: UserProfile;
}

function loadStoredAuth(): StoredAuth | null {
  try {
    const raw = sessionStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    return JSON.parse(raw) as StoredAuth;
  } catch {
    return null;
  }
}

export function App() {
  const [auth, setAuth] = useState<StoredAuth | null>(loadStoredAuth);
  const [sessionMessage, setSessionMessage] = useState<string | null>(null);
  const [activeTab, setActiveTab] = useState<Tab>('dashboard');
  const [schools, setSchools] = useState<School[]>([]);
  const [selectedSchoolId, setSelectedSchoolId] = useState('');

  useEffect(() => {
    setUnauthorizedHandler(() => {
      sessionStorage.removeItem(STORAGE_KEY);
      setAuth(null);
      setSelectedSchoolId('');
      setSessionMessage('Your session expired or became invalid. Please sign in again.');
    });
    return () => setUnauthorizedHandler(null);
  }, []);

  useEffect(() => {
    if (!auth) {
      setSchools([]);
      setSelectedSchoolId('');
      return;
    }

    api
      .getSchools(auth.token)
      .then(setSchools)
      .catch(() => {
        // 401 is handled globally by setUnauthorizedHandler
      });
  }, [auth]);

  function handleLoginSuccess(response: LoginResponse) {
    const next: StoredAuth = { token: response.accessToken, user: response.user };
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(next));
    setSessionMessage(null);
    setAuth(next);
    setActiveTab('dashboard');
    setSelectedSchoolId('');
  }

  function handleLogout() {
    sessionStorage.removeItem(STORAGE_KEY);
    setSessionMessage(null);
    setAuth(null);
    setSelectedSchoolId('');
  }

  if (!auth) {
    return <LoginView onSuccess={handleLoginSuccess} sessionMessage={sessionMessage} />;
  }

  const { user, token } = auth;
  const canViewAudit = user.role === 'TrustAdmin' || user.role === 'SchoolAdmin';

  const tabMeta: Record<Tab, { title: string; subtitle: string }> = {
    dashboard: {
      title: 'Attendance & Safeguarding Overview',
      subtitle: 'Live SQL-aggregated attendance rates, persistent absence alerts, and pastoral load',
    },
    registers: {
      title: 'Attendance Registers',
      subtitle: 'Record AM/PM UK DfE attendance marks with automatic amendment auditing',
    },
    incidents: {
      title: 'Behaviour & Safeguarding',
      subtitle: 'Log commendations, behavioural incidents, and pastoral workflow status updates',
    },
    audit: {
      title: 'Audit Trail',
      subtitle: 'Accountability ledger of register amendments and behaviour record mutations',
    },
  };

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="sidebar-logo">
          <h1>
            <span className="logo-dot" aria-hidden="true" />
            TrustPulse
          </h1>
          <span>Thames Valley Academies Trust</span>
        </div>

        <nav className="nav-list" aria-label="Primary navigation">
          <button
            type="button"
            className={`nav-btn ${activeTab === 'dashboard' ? 'active' : ''}`}
            onClick={() => setActiveTab('dashboard')}
          >
            Dashboard
          </button>
          <button
            type="button"
            className={`nav-btn ${activeTab === 'registers' ? 'active' : ''}`}
            onClick={() => setActiveTab('registers')}
          >
            Attendance Register
          </button>
          <button
            type="button"
            className={`nav-btn ${activeTab === 'incidents' ? 'active' : ''}`}
            onClick={() => setActiveTab('incidents')}
          >
            Behaviour Log
          </button>
          {canViewAudit && (
            <button
              type="button"
              className={`nav-btn ${activeTab === 'audit' ? 'active' : ''}`}
              onClick={() => setActiveTab('audit')}
            >
              Audit Trail
            </button>
          )}
        </nav>

        <div className="sidebar-user">
          <div>
            <div className="user-name">{user.fullName}</div>
            <div className="user-meta">
              {user.role} &middot; {user.schoolName ?? 'All Trust Schools'}
            </div>
          </div>
          <button type="button" className="btn btn-ghost btn-sm" onClick={handleLogout}>
            Sign out / Switch role
          </button>
        </div>
      </aside>

      <div className="main-area">
        {IS_DEMO_MODE && (
          <div className="demo-ribbon">
            <span>
              Interactive browser demo (seeded data &middot; resets on page refresh) &mdash; full
              .NET 10 + PostgreSQL + Testcontainers backend in the repo.
            </span>
            <a
              href="https://github.com/Bethashcroft/trustpulse-mis"
              target="_blank"
              rel="noreferrer"
            >
              View source on GitHub &rarr;
            </a>
          </div>
        )}
        <header className="topbar">
          <div className="topbar-title">
            <h2>{tabMeta[activeTab].title}</h2>
            <p>{tabMeta[activeTab].subtitle}</p>
          </div>

          <div className="topbar-controls">
            {user.role === 'TrustAdmin' ? (
              <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: '0.85rem' }}>
                <span style={{ color: 'var(--text-secondary)', fontWeight: 600 }}>School scope:</span>
                <select
                  className="select"
                  value={selectedSchoolId}
                  onChange={(e) => setSelectedSchoolId(e.target.value)}
                  aria-label="Filter by school"
                >
                  <option value="">All Trust Schools ({schools.length})</option>
                  {schools.map((s) => (
                    <option key={s.id} value={s.id}>
                      {s.name}
                    </option>
                  ))}
                </select>
              </label>
            ) : (
              <span className="scope-badge">
                Scoped: {user.schoolName} ({user.role})
              </span>
            )}
          </div>
        </header>

        <main className="content">
          {activeTab === 'dashboard' && (
            <DashboardView token={token} user={user} selectedSchoolId={selectedSchoolId} />
          )}
          {activeTab === 'registers' && (
            <RegisterView token={token} selectedSchoolId={selectedSchoolId} />
          )}
          {activeTab === 'incidents' && (
            <IncidentsView token={token} user={user} selectedSchoolId={selectedSchoolId} />
          )}
          {activeTab === 'audit' && canViewAudit && (
            <AuditView token={token} selectedSchoolId={selectedSchoolId} />
          )}
        </main>
      </div>
    </div>
  );
}
export default App;
