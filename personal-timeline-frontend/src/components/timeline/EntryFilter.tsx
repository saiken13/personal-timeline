// src/components/timeline/EntryFilter.tsx
import React from 'react';

export interface EntryFilterState {
  search: string;
  type: 'all' | 'Achievement' | 'Activity' | 'Milestone' | 'Memory';
  source:
    | 'all'
    | 'manual'
    | 'spotify'
    | 'steam'
    | 'strava'
    | 'github';
}

interface EntryFilterProps {
  value: EntryFilterState;
  onChange: (value: EntryFilterState) => void;
}

export const EntryFilter: React.FC<EntryFilterProps> = ({ value, onChange }) => {
  const update = (patch: Partial<EntryFilterState>) =>
    onChange({ ...value, ...patch });

  return (
    <div className="entry-filter">
      <div className="field">
        <label className="field-label">Search</label>
        <input
          className="field-input"
          value={value.search}
          onChange={(e) => update({ search: e.target.value })}
          placeholder="Search by title, description, or category"
        />
      </div>

      <div className="field-grid">
        <div className="field">
          <label className="field-label">Type</label>
          <select
            className="field-input"
            value={value.type}
            onChange={(e) =>
              update({
                type: e.target.value as EntryFilterState['type'],
              })
            }
          >
            <option value="all">All</option>
            <option value="Activity">Activity</option>
            <option value="Achievement">Achievement</option>
            <option value="Milestone">Milestone</option>
            <option value="Memory">Memory</option>
          </select>
        </div>

        <div className="field">
          <label className="field-label">Source</label>
          <select
            className="field-input"
            value={value.source}
            onChange={(e) =>
              update({
                source: e.target.value as EntryFilterState['source'],
              })
            }
          >
            <option value="all">All</option>
            <option value="manual">Manual</option>
            <option value="spotify">Spotify</option>
            <option value="steam">Steam</option>
            <option value="strava">Strava</option>
            <option value="github">GitHub</option>
          </select>
        </div>
      </div>
    </div>
  );
};
