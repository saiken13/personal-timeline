// src/services/timelineService.ts
import type {
  TimelineEntry,
  CreateTimelineEntryDto,
} from '../types/TimelineEntry';

const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL || 'http://localhost:5104';

export async function fetchTimeline(): Promise<TimelineEntry[]> {
  const res = await fetch(`${API_BASE_URL}/api/timeline`, {
    credentials: 'include',
  });

  if (!res.ok) {
    throw new Error(`Failed to load timeline (${res.status})`);
  }

  return res.json();
}

export async function createTimelineEntry(
  payload: CreateTimelineEntryDto,
): Promise<TimelineEntry> {
  const res = await fetch(`${API_BASE_URL}/api/timeline`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    credentials: 'include',
    body: JSON.stringify(payload),
  });

  if (!res.ok) {
    throw new Error('Failed to create timeline entry');
  }

  return res.json();
}

export async function updateTimelineEntry(
  id: number,
  updates: Partial<TimelineEntry>,
): Promise<TimelineEntry> {
  const res = await fetch(`${API_BASE_URL}/api/timeline/${id}`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    credentials: 'include',
    body: JSON.stringify(updates),
  });

  if (!res.ok) {
    throw new Error('Failed to update timeline entry');
  }

  return res.json();
}

export async function deleteTimelineEntry(id: number): Promise<void> {
  const res = await fetch(`${API_BASE_URL}/api/timeline/${id}`, {
    method: 'DELETE',
    credentials: 'include',
  });

  if (!res.ok) {
    throw new Error('Failed to delete timeline entry');
  }
}

export async function uploadTimelineImage(file: File): Promise<string> {
  const formData = new FormData();
  formData.append('file', file);

  const res = await fetch(`${API_BASE_URL}/api/timeline/upload-image`, {
    method: 'POST',
    body: formData,
    credentials: 'include',
  });

  if (!res.ok) {
    throw new Error(`Failed to upload image (${res.status})`);
  }

  const data = (await res.json()) as { imageUrl: string };
  return data.imageUrl;
}
