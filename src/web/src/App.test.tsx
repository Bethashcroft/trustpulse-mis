import { render, screen } from '@testing-library/react';
import { describe, expect, it, vi, beforeEach } from 'vitest';
import { App } from './App';

describe('TrustPulse App', () => {
  beforeEach(() => {
    sessionStorage.clear();
    vi.restoreAllMocks();
  });

  it('renders login screen with demo personas when unauthenticated', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(
        JSON.stringify([
          {
            email: 'trust.admin@tvat.org.uk',
            fullName: 'Eleanor Shaw',
            role: 'TrustAdmin',
            scopeLabel: 'All 3 schools',
          },
        ]),
        { status: 200, headers: { 'Content-Type': 'application/json' } },
      ),
    );

    render(<App />);
    expect(screen.getByRole('heading', { name: /TrustPulse MIS/i })).toBeInTheDocument();
    expect(await screen.findByText('Eleanor Shaw')).toBeInTheDocument();
  });

  it('hides Audit Trail navigation for Teacher role', async () => {
    sessionStorage.setItem(
      'trustpulse_auth',
      JSON.stringify({
        token: 'fake-jwt',
        user: {
          id: 'u1',
          email: 's.clarke@oakwood.tvat.org.uk',
          fullName: 'Sarah Clarke',
          role: 'Teacher',
          schoolId: 's1',
          schoolName: 'Oakwood Academy',
        },
      }),
    );

    vi.spyOn(globalThis, 'fetch').mockImplementation((input) => {
      const url = typeof input === 'string' ? input : input.toString();
      if (url.includes('/api/schools')) {
        return Promise.resolve(
          new Response(JSON.stringify([{ id: 's1', name: 'Oakwood Academy', urn: '142801', phase: 'Secondary', town: 'Reading' }]), {
            status: 200,
            headers: { 'Content-Type': 'application/json' },
          }),
        );
      }
      return Promise.resolve(
        new Response(
          JSON.stringify({
            scopeLabel: 'My Assigned Classes',
            totalStudents: 32,
            overallAttendanceRate: 94.5,
            totalSessionsRecorded: 1920,
            persistentAbsenceCount: 2,
            openIncidentsCount: 3,
            safeguardingOpenCount: 1,
            weeklyTrend: [],
            persistentAbsenceAlerts: [],
            schoolComparisons: [],
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } },
        ),
      );
    });

    render(<App />);
    expect(await screen.findByText('94.5%')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Attendance Register/i })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Audit Trail/i })).not.toBeInTheDocument();
  });

  it('signs out cleanly and displays session-expired message on 401', async () => {
    sessionStorage.setItem(
      'trustpulse_auth',
      JSON.stringify({
        token: 'expired-jwt',
        user: {
          id: 'u1',
          email: 'trust.admin@tvat.org.uk',
          fullName: 'Eleanor Shaw',
          role: 'TrustAdmin',
          schoolId: null,
          schoolName: null,
        },
      }),
    );

    vi.spyOn(globalThis, 'fetch').mockImplementation((input) => {
      const url = typeof input === 'string' ? input : input.toString();
      if (url.includes('/api/auth/demo-accounts')) {
        return Promise.resolve(
          new Response(JSON.stringify([]), {
            status: 200,
            headers: { 'Content-Type': 'application/json' },
          }),
        );
      }
      return Promise.resolve(new Response(null, { status: 401 }));
    });

    render(<App />);
    expect(await screen.findByText(/session expired/i)).toBeInTheDocument();
    expect(sessionStorage.getItem('trustpulse_auth')).toBeNull();
  });
});
