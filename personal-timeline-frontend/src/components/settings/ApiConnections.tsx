// src/components/settings/ApiConnections.tsx
import React, { useEffect, useState } from 'react';
import { useAuth } from '../../hooks/useAuth';
import {
  fetchConnections,
  toggleConnection,
  syncConnection,
} from '../../services/apiService';
import type {
  ApiConnection,
  ApiProviderId,
} from '../../types/ApiConnection';

const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL || 'http://localhost:5104';

// We show only these providers in the UI.
const PROVIDERS: {
  id: ApiProviderId;
  label: string;
  description: string;
}[] = [
  {
    id: 'github',
    label: 'GitHub',
    description: 'Pull your most recent project from GitHub into your timeline.',
  },
  {
    id: 'spotify',
    label: 'Spotify',
    description: 'Capture listening milestones and recent tracks.',
  },
  {
    id: 'steam',
    label: 'Steam',
    description: 'Log your most recently played or most-played game.',
  },
  {
    id: 'strava',
    label: 'Strava',
    description: 'Sync your latest runs and rides from Strava.',
  },
];

// helper: parse API dates as UTC if they lack timezone info
const parseApiDate = (iso?: string | null) => {
  if (!iso) return null;

  if (/[Zz]|[+-]\d{2}:?\d{2}$/.test(iso)) {
    // has timezone or Z
    return new Date(iso);
  }

  // no timezone → assume UTC
  return new Date(iso + 'Z');
};

// helper for showing local timestamps
const formatDateTime = (iso?: string | null) => {
  const d = parseApiDate(iso);
  if (!d || Number.isNaN(d.getTime())) return '—';
  return d.toLocaleString();
};

export const ApiConnections: React.FC = () => {
  const { user } = useAuth();
  const [connections, setConnections] = useState<ApiConnection[]>([]);
  const [loading, setLoading] = useState(false);

  const [updating, setUpdating] = useState<
    Partial<Record<ApiProviderId, boolean>>
  >({});
  const [syncing, setSyncing] = useState<
    Partial<Record<ApiProviderId, boolean>>
  >({});

  const [error, setError] = useState<string | null>(null);

  // ------------ shared loader so we can reuse after sync/toggle ------------
  const loadConnections = async () => {
    if (!user) return;

    try {
      setLoading(true);
      setError(null);
      const data = await fetchConnections();
      setConnections(data);
    } catch (err) {
      console.error('Failed to load connections', err);
      setError('Failed to load connections.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void loadConnections();
  }, [user]);

  const isProviderConnected = (provider: ApiProviderId) =>
    connections.some((c) => c.provider === provider && c.isActive);

  const getConnection = (provider: ApiProviderId) =>
    connections.find((c) => c.provider === provider);

  const handleToggle = async (
    provider: ApiProviderId,
    currentlyConnected: boolean,
  ) => {
    if (!user) return;

    // GitHub / Spotify / Strava connect via full OAuth flow
    if (
      !currentlyConnected &&
      (provider === 'github' || provider === 'spotify' || provider === 'strava')
    ) {
      // This will redirect to backend OAuth start and then back to frontend.
      window.location.href = `${API_BASE_URL}/auth/${provider}/start`;
      return;
    }

    setUpdating((prev) => ({ ...prev, [provider]: true }));

    try {
      setError(null);

      await toggleConnection(provider);
      // 🔥 Always reload from server so UI reflects latest state
      await loadConnections();
    } catch (err) {
      console.error('Failed to update connection', err);
      setError('Failed to update connection.');
    } finally {
      setUpdating((prev) => ({ ...prev, [provider]: false }));
    }
  };

  const handleSync = async (provider: ApiProviderId) => {
    if (!user) return;

    setSyncing((prev) => ({ ...prev, [provider]: true }));
    try {
      setError(null);
      await syncConnection(provider);

      // refresh connection info so "last synced" updates
      await loadConnections();

      // After sync, go to Timeline so user sees the new entries
      if (
        provider === 'spotify' ||
        provider === 'strava' ||
        provider === 'github' ||
        provider === 'steam'
      ) {
        window.location.href = '/timeline';
      }
    } catch (err) {
      console.error('Failed to sync connection', err);
      setError('Failed to sync connection.');
    } finally {
      setSyncing((prev) => ({ ...prev, [provider]: false }));
    }
  };

  // Providers that show a manual "Sync" button in the UI
  const providersWithSync: ApiProviderId[] = [
    'github',
    'spotify',
    'steam',
    'strava',
  ];

  return (
    <div className="page-container">
      <div className="page-header">
        <div className="page-header-main">
          <div className="page-header-icon">🔗</div>
          <div>
            <h1 className="page-header-title">Connections</h1>
            <p className="page-header-subtitle">
              Connect your favorite platforms. Google handles sign-in; GitHub,
              Spotify, Steam, and Strava add rich activity to your timeline.
            </p>
          </div>
        </div>
      </div>

      {error && (
        <div
          style={{
            marginBottom: '1rem',
            padding: '0.75rem 1rem',
            borderRadius: '0.6rem',
            background: 'var(--danger-soft)',
            color: 'var(--danger)',
            fontSize: '0.85rem',
            border: '1px solid #fecaca',
          }}
        >
          {error}
        </div>
      )}

      {loading && <p className="empty-text">Loading connections…</p>}

      <div className="section-list">
        {PROVIDERS.map((p) => {
          const connected = isProviderConnected(p.id);
          const conn = getConnection(p.id);
          const isToggling = !!updating[p.id];
          const isSyncing = !!syncing[p.id];
          const canSync = connected && providersWithSync.includes(p.id);

          const connectedLabel = connected
            ? conn?.connectedAt
              ? formatDateTime(conn.connectedAt)
              : 'Unknown'
            : 'Not connected';

          const lastSyncLabel = connected
            ? conn?.lastSyncAt
              ? formatDateTime(conn.lastSyncAt)
              : 'Not yet synced'
            : '—';

          return (
            <div key={p.id} className="card">
              <div
                style={{
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'space-between',
                  gap: '1rem',
                  flexWrap: 'wrap',
                }}
              >
                <div style={{ flex: 1, minWidth: '200px' }}>
                  <h3
                    style={{
                      fontSize: '0.95rem',
                      fontWeight: 600,
                      color: 'var(--text-main)',
                      marginBottom: '0.25rem',
                    }}
                  >
                    {p.label}
                  </h3>
                  <p
                    style={{
                      fontSize: '0.8rem',
                      color: 'var(--text-muted)',
                      marginTop: '0.15rem',
                    }}
                  >
                    {p.description}
                  </p>

                  <p
                    style={{
                      fontSize: '0.78rem',
                      color: 'var(--text-soft)',
                      marginTop: '0.35rem',
                    }}
                  >
                    <span>
                      <strong>Connected:</strong> {connectedLabel}
                    </span>
                    {' · '}
                    <span>
                      <strong>Last synced:</strong> {lastSyncLabel}
                    </span>
                  </p>
                </div>

                <div
                  style={{
                    display: 'flex',
                    alignItems: 'center',
                    gap: '0.5rem',
                    flexWrap: 'wrap',
                  }}
                >
                  {canSync && (
                    <button
                      onClick={() => handleSync(p.id)}
                      disabled={isSyncing}
                      className="btn-pill btn-sync"
                    >
                      <span className="icon">🔄</span>
                      {isSyncing ? 'Syncing…' : 'Sync Now'}
                    </button>
                  )}

                  <button
                    onClick={() => handleToggle(p.id, connected)}
                    disabled={isToggling}
                    className={
                      connected
                        ? 'btn-pill btn-disconnect'
                        : 'btn-pill btn-sync'
                    }
                    style={{ minWidth: connected ? '110px' : '140px' }}
                  >
                    {isToggling ? (
                      <>
                        <span className="icon">⏳</span>
                        Updating…
                      </>
                    ) : connected ? (
                      <>
                        <span className="icon">🔌</span>
                        Disconnect
                      </>
                    ) : (
                      <>
                        <span className="icon">✨</span>
                        Connect {p.label}
                      </>
                    )}
                  </button>
                </div>
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
};
