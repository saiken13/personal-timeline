// src/pages/Dashboard.tsx
import React, { useEffect } from 'react';
import { useTimelineContext } from '../context/TimelineContext';

const Dashboard: React.FC = () => {
  const { entries, isLoading, error, refresh } = useTimelineContext();

  // Make sure we refresh if user lands directly on Dashboard
  useEffect(() => {
    void refresh();
  }, [refresh]);

  const total = entries.length;
  const fromConnected = entries.filter((e) => e.sourceApi).length;
  const manual = entries.filter((e) => !e.sourceApi).length;

  const recentEntries = [...entries]
    .sort(
      (a, b) =>
        new Date(b.eventDate).getTime() - new Date(a.eventDate).getTime(),
    )
    .slice(0, 5);

  return (
    <section className="section">
      <h2 className="section-title">Dashboard</h2>
      <p className="section-subtitle">
        Overview of your digital life and recent activity.
      </p>

      {isLoading && <p>Loading timeline…</p>}
      {error && <p className="error-text">{error}</p>}

      <div className="dashboard-grid">
        <div className="stat-card">
          <h3 className="stat-label">Total entries</h3>
          <p className="stat-number">{total}</p>
        </div>
        <div className="stat-card">
          <h3 className="stat-label">From connected apps</h3>
          <p className="stat-number">{fromConnected}</p>
        </div>
        <div className="stat-card">
          <h3 className="stat-label">Manual entries</h3>
          <p className="stat-number">{manual}</p>
        </div>
      </div>

      <section className="mt-8">
        <h3 className="section-subtitle">Recent Entries</h3>

        {recentEntries.length === 0 && !isLoading && (
          <p>No entries yet—start by adding your first one!</p>
        )}

        {recentEntries.length > 0 && (
          <ul className="recent-list">
            {recentEntries.map((entry) => (
              <li key={entry.id} className="recent-entry">
                <div className="recent-entry-header">
                  <span className="recent-entry-title">{entry.title}</span>
                  {entry.sourceApi && (
                    <span className="chip chip-source">
                      {entry.sourceApi.toUpperCase()}
                    </span>
                  )}
                </div>
                {entry.description && (
                  <p className="recent-entry-desc">{entry.description}</p>
                )}
              </li>
            ))}
          </ul>
        )}
      </section>
    </section>
  );
};

export default Dashboard;
