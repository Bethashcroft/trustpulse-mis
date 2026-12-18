import { useEffect, useState, type FormEvent } from 'react';
import { api, ApiError, IS_DEMO_MODE } from '../api';
import type { DemoAccount, LoginResponse } from '../types';

const DEMO_PASSWORD = 'TrustPulse2026!';

interface LoginViewProps {
  onSuccess: (auth: LoginResponse) => void;
  sessionMessage?: string | null;
}

export function LoginView({ onSuccess, sessionMessage }: LoginViewProps) {
  const [email, setEmail] = useState('trust.admin@tvat.org.uk');
  const [password, setPassword] = useState(DEMO_PASSWORD);
  const [demoAccounts, setDemoAccounts] = useState<DemoAccount[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    api
      .getDemoAccounts()
      .then(setDemoAccounts)
      .catch(() => {
        // Fallback if backend is warming up
        setDemoAccounts([
          {
            email: 'trust.admin@tvat.org.uk',
            fullName: 'Eleanor Shaw',
            role: 'TrustAdmin',
            scopeLabel: 'All 3 schools (Trust-wide)',
          },
          {
            email: 'admin@oakwood.tvat.org.uk',
            fullName: 'David Patel',
            role: 'SchoolAdmin',
            scopeLabel: 'Oakwood Academy only',
          },
          {
            email: 's.clarke@oakwood.tvat.org.uk',
            fullName: 'Sarah Clarke',
            role: 'Teacher',
            scopeLabel: 'Oakwood — 9A & 10B Maths only',
          },
        ]);
      });
  }, []);

  async function signIn(loginEmail: string, loginPassword: string) {
    setError(null);
    setLoading(true);
    try {
      const response = await api.login(loginEmail, loginPassword);
      onSuccess(response);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Unable to reach TrustPulse API.');
    } finally {
      setLoading(false);
    }
  }

  function handleSubmit(e: FormEvent) {
    e.preventDefault();
    void signIn(email, password);
  }

  return (
    <div className="login-shell">
      <div className="login-card">
        <section className="login-brand">
          <div>
            <span className="brand-pill">Thames Valley Academies Trust</span>
            <h1>TrustPulse MIS</h1>
            <p>
              Multi-Academy Trust attendance, behaviour tracking, and real-time persistent-absence
              analytics with server-enforced school &amp; class permissions.
            </p>
          </div>

          <div className="demo-list">
            <p className="demo-list-heading">One-click demo personas</p>
            {demoAccounts.map((acc) => (
              <button
                key={acc.email}
                type="button"
                className="demo-btn"
                disabled={loading}
                onClick={() => {
                  setEmail(acc.email);
                  setPassword(DEMO_PASSWORD);
                  void signIn(acc.email, DEMO_PASSWORD);
                }}
              >
                <div className="demo-btn-top">
                  <span>{acc.fullName}</span>
                  <span className="role-chip">{acc.role}</span>
                </div>
                <div className="demo-btn-sub">
                  {acc.email} &middot; {acc.scopeLabel}
                </div>
              </button>
            ))}
          </div>
        </section>

        <section className="login-form-panel">
          <h2>Sign in</h2>
          <p>Use any seeded staff account or pick a role on the left to inspect RBAC boundaries.</p>

          {(error ?? sessionMessage) && (
            <div role="alert" className="banner banner-error" style={{ marginBottom: 16 }}>
              {error ?? sessionMessage}
            </div>
          )}

          <form onSubmit={handleSubmit}>
            <div className="field">
              <label htmlFor="email">Staff email</label>
              <input
                id="email"
                type="email"
                className="input"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                required
                autoComplete="username"
              />
            </div>

            <div className="field">
              <label htmlFor="password">Password</label>
              <input
                id="password"
                type="password"
                className="input"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                required
                autoComplete="current-password"
              />
            </div>

            <button
              type="submit"
              className="btn btn-primary"
              style={{ width: '100%', marginTop: 6 }}
              disabled={loading}
            >
              {loading ? 'Signing in…' : 'Sign in to TrustPulse'}
            </button>
          </form>

          {IS_DEMO_MODE && (
            <p className="login-demo-footnote">
              Running in interactive browser demo mode.{' '}
              <a
                href="https://github.com/Bethashcroft/trustpulse-mis"
                target="_blank"
                rel="noreferrer"
              >
                Inspect the .NET 10 + PostgreSQL backend on GitHub &rarr;
              </a>
            </p>
          )}
        </section>
      </div>
    </div>
  );
}
