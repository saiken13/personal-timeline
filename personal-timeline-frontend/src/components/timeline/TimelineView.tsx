// src/components/timeline/TimelineView.tsx
import React, { useEffect, useMemo, useState } from 'react';
import { Header } from '../layout/Header';
import { useTimelineContext } from '../../context/TimelineContext';
import { EntryForm } from './EntryForm';
import { EntryFilter } from './EntryFilter';
import type { EntryFilterState } from './EntryFilter';
import { TimelineEntryCard } from './TimelineEntry';

export const TimelineView: React.FC = () => {
  const {
    entries,
    addEntry,
    updateEntry,
    deleteEntry,
    refresh,
    isLoading,
    error,
  } = useTimelineContext();

  const [filter, setFilter] = useState<EntryFilterState>({
    search: '',
    type: 'all',
    source: 'all',
  });

  // always refresh when Timeline page mounts
  useEffect(() => {
    void refresh();
  }, [refresh]);

  const filteredEntries = useMemo(
    () =>
      entries
        .filter((e) => {
          if (filter.type !== 'all' && e.entryType !== filter.type) return false;

          const src = (e.sourceApi ?? 'manual').toLowerCase();
          if (filter.source !== 'all' && src !== filter.source) return false;

          if (filter.search.trim()) {
            const text = (
              (e.title ?? '') +
              ' ' +
              (e.description ?? '') +
              ' ' +
              (e.category ?? '')
            ).toLowerCase();
            if (!text.includes(filter.search.toLowerCase())) return false;
          }

          return true;
        })
        .sort(
          (a, b) =>
            new Date(b.eventDate).getTime() -
            new Date(a.eventDate).getTime(),
        ),
    [entries, filter],
  );

  return (
    <div className="page-container">
      <Header
        title="Timeline"
        subtitle="View and curate your personal digital history."
        icon={<span className="header-icon">📚</span>}
      />

      {error && (
        <p
          className="empty-text"
          style={{ color: '#b91c1c', marginBottom: '0.5rem' }}
        >
          {error}
        </p>
      )}
      {isLoading && (
        <p className="empty-text" style={{ marginBottom: '0.5rem' }}>
          Loading timeline…
        </p>
      )}

      <div className="timeline-layout">
        <div className="timeline-left">
          <div className="card">
            <h2 className="section-title">Add Timeline Entry</h2>
            <EntryForm onCreate={addEntry} />
          </div>

          <div className="card">
            <h2 className="section-title">Filters</h2>
            <EntryFilter value={filter} onChange={setFilter} />
          </div>
        </div>

        <div className="timeline-right">
          <div className="card">
            <h2 className="section-title">
              Entries ({filteredEntries.length})
            </h2>
            <div className="timeline-list">
              {filteredEntries.map((entry) => (
                <TimelineEntryCard
                  key={entry.id}
                  entry={entry}
                  onDelete={() => deleteEntry(entry.id)}
                  onUpdate={updateEntry}
                />
              ))}

              {!isLoading && filteredEntries.length === 0 && (
                <p className="empty-text">
                  No entries match your filters. Try adding a new milestone or
                  relaxing the filters.
                </p>
              )}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};
