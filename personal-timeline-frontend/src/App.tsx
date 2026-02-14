// src/App.tsx
import React, { useEffect } from 'react';
import {
  BrowserRouter,
  Routes,
  Route,
  Outlet,
} from 'react-router-dom';
import { Navigation } from './components/layout/Navigation';
import { Footer } from './components/layout/Footer';
import { TimelineView } from './components/timeline/TimelineView';
import { ApiConnections } from './components/settings/ApiConnections';
import { LoginForm } from './components/auth/LoginForm';
import { OAuthCallback } from './components/auth/OAuthCallback';
import { ProtectedRoute } from './components/auth/ProtectedRoute';
import { useTimeline } from './hooks/useTimeline';
import { Header } from './components/layout/Header';
import { ProfilePage } from './pages/ProfilePage';

const DashboardPage: React.FC = () => {
  const { entries, isLoading, error, refresh } = useTimeline();

  // Make sure we refresh if user lands directly on Dashboard
  useEffect(() => {
    void refresh();
  }, [refresh]);

  const total = entries.length;

  // entries from connected apps (any non-null, non-'manual' sourceApi)
  const fromApis = entries.filter(
    (e) => e.sourceApi && e.sourceApi !== 'manual',
  ).length;

  // manual entries = total - fromApis (since manual ones have sourceApi null)
  const manual = total - fromApis;

  const recentEntries = [...entries]
    .sort(
      (a, b) =>
        new Date(b.eventDate).getTime() -
        new Date(a.eventDate).getTime(),
    )
    .slice(0, 4);

  return (
    <div className="page-container">
      <Header
        title="Dashboard"
        subtitle="Overview of your digital life and recent activity."
        icon={<span className="header-icon">📊</span>}
      />

      {isLoading && (
        <p className="empty-text" style={{ marginBottom: '0.5rem' }}>
          Loading timeline…
        </p>
      )}
      {error && (
        <p
          className="empty-text"
          style={{ color: '#b91c1c', marginBottom: '0.5rem' }}
        >
          {error}
        </p>
      )}

      <div className="stats-grid">
        <div className="stat-card">
          <p className="stat-label">Total Entries</p>
          <p className="stat-value">{total}</p>
        </div>
        <div className="stat-card">
          <p className="stat-label">From Connected Apps</p>
          <p className="stat-value">{fromApis}</p>
        </div>
        <div className="stat-card">
          <p className="stat-label">Manual Entries</p>
          <p className="stat-value">{manual}</p>
        </div>
      </div>

      <div className="section">
        <h2 className="section-title">Recent Entries</h2>
        <div className="section-list">
          {recentEntries.map((e) => (
            <div key={e.id} className="recent-entry">
              <div>
                <p className="recent-entry-title">{e.title}</p>
                <p className="recent-entry-desc">{e.description}</p>
              </div>
              <div className="recent-entry-meta">
                <div>
                  {new Date(e.eventDate).toLocaleDateString()}
                </div>
                <div>{e.sourceApi ?? 'manual'}</div>
              </div>
            </div>
          ))}

          {!isLoading && recentEntries.length === 0 && (
            <p className="empty-text">
              No entries yet—start by adding your first one!
            </p>
          )}
        </div>
      </div>
    </div>
  );
};

const AboutPage: React.FC = () => (
  <div className="page-container">
    <Header
      title="About Personal Timeline"
      subtitle="A comprehensive timeline app that integrates Spotify, Steam, Strava, and GitHub."
      icon={<span className="header-icon">ℹ️</span>}
    />

    <div className="about-grid">
      <div className="about-card">
        <h3 className="section-title">Features</h3>
        <ul className="about-list">
          <li>Automatic timeline entries from your favorite apps.</li>
          <li>Manual milestones, achievements, and memories.</li>
          <li>Search &amp; filter across all your activity.</li>
          <li>Secure OAuth authentication and per-user data.</li>
        </ul>
      </div>
      <div className="about-card">
        <h3 className="section-title">Integrations</h3>
        <ul className="about-list">
          <li>Spotify – listening history and recent tracks.</li>
          <li>Steam – gaming activity and playtime snapshots.</li>
          <li>Strava – fitness activities like runs and rides.</li>
          <li>GitHub – your most recently active project.</li>
        </ul>
      </div>
    </div>
  </div>
);

const ShellLayout: React.FC = () => (
  <div className="app-shell">
    <Navigation />
    <main className="main-content">
      <Outlet />
    </main>
    <Footer />
  </div>
);

export const App: React.FC = () => {
  return (
    <BrowserRouter>
      <Routes>
        {/* All main app pages share the nav + footer */}
        <Route element={<ShellLayout />}>
          <Route
            path="/"
            element={
              <ProtectedRoute>
                <DashboardPage />
              </ProtectedRoute>
            }
          />
          <Route
            path="/timeline"
            element={
              <ProtectedRoute>
                <TimelineView />
              </ProtectedRoute>
            }
          />
          <Route
            path="/connections"
            element={
              <ProtectedRoute>
                <ApiConnections />
              </ProtectedRoute>
            }
          />
          <Route
            path="/profile"
            element={
              <ProtectedRoute>
                <ProfilePage />
              </ProtectedRoute>
            }
          />
          <Route path="/about" element={<AboutPage />} />
        </Route>

        {/* Auth pages (no nav / footer) */}
        <Route path="/login" element={<LoginForm />} />
        <Route path="/oauth/callback" element={<OAuthCallback />} />
      </Routes>
    </BrowserRouter>
  );
};
