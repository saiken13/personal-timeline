// src/context/TimelineContext.tsx
import React, {
  createContext,
  useContext,
  useState,
  useCallback,
  useEffect,
} from 'react';

import {
  fetchTimeline,
  createTimelineEntry,
  updateTimelineEntry,
  deleteTimelineEntry,
} from '../services/timelineService';

import type {
  TimelineEntry,
  CreateTimelineEntryDto,
} from '../types/TimelineEntry';

interface TimelineContextValue {
  entries: TimelineEntry[];
  isLoading: boolean;
  error: string | null;
  refresh: () => Promise<void>;
  addEntry: (payload: CreateTimelineEntryDto) => Promise<void>;
  updateEntry: (id: number, updates: Partial<TimelineEntry>) => Promise<void>;
  deleteEntry: (id: number) => Promise<void>;
}

const TimelineContext = createContext<TimelineContextValue | undefined>(
  undefined,
);

export const TimelineProvider: React.FC<{ children: React.ReactNode }> = ({
  children,
}) => {
  const [entries, setEntries] = useState<TimelineEntry[]>([]);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    try {
      setIsLoading(true);
      setError(null);
      const data = await fetchTimeline();
      setEntries(data);
    } catch (err) {
      console.error('Failed to load timeline', err);
      setError(
        err instanceof Error ? err.message : 'Failed to load timeline',
      );
    } finally {
      setIsLoading(false);
    }
  }, []);

  // load once on app start
  useEffect(() => {
    void load();
  }, [load]);

  const addEntry = async (payload: CreateTimelineEntryDto) => {
    try {
      setError(null);
      const created = await createTimelineEntry(payload);
      // newest first
      setEntries((prev) => [created, ...prev]);
    } catch (err) {
      console.error('Failed to create entry', err);
      setError(err instanceof Error ? err.message : 'Failed to create entry');
    }
  };

  const updateEntry = async (id: number, updates: Partial<TimelineEntry>) => {
    try {
      setError(null);
      const updated = await updateTimelineEntry(id, updates);
      setEntries((prev) => prev.map((e) => (e.id === id ? updated : e)));
    } catch (err) {
      console.error('Failed to update entry', err);
      setError(err instanceof Error ? err.message : 'Failed to update entry');
    }
  };

  const deleteEntryFn = async (id: number) => {
    try {
      setError(null);
      await deleteTimelineEntry(id);
      setEntries((prev) => prev.filter((e) => e.id !== id));
    } catch (err) {
      console.error('Failed to delete entry', err);
      setError(err instanceof Error ? err.message : 'Failed to delete entry');
    }
  };

  const value: TimelineContextValue = {
    entries,
    isLoading,
    error,
    refresh: load,
    addEntry,
    updateEntry,
    deleteEntry: deleteEntryFn,
  };

  return (
    <TimelineContext.Provider value={value}>
      {children}
    </TimelineContext.Provider>
  );
};

// eslint-disable-next-line react-refresh/only-export-components
export const useTimelineContext = (): TimelineContextValue => {
  const ctx = useContext(TimelineContext);
  if (!ctx) {
    throw new Error('useTimelineContext must be used within a TimelineProvider');
  }
  return ctx;
};
