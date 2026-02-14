// src/types/TimelineEntry.ts

export interface TimelineEntry {
  id: number;
  userId: number;

  title: string;
  description?: string | null;
  eventDate: string; // ISO string from backend
  entryType: string; // "Achievement", "Activity", "Milestone", "Memory"
  category: string;

  imageUrl?: string | null;
  externalUrl?: string | null;

  // e.g. "spotify" | "steam" | "myfitnesspal" | "github" | "manual"
  sourceApi?: string | null;
  externalId?: string | null;

  // keep as simple string for now (can store JSON later)
  metadata?: string | null;

  createdAt: string;
  updatedAt: string;
}

// payload when creating a new entry
export type CreateTimelineEntry = {
  userId: number;
  title: string;
  description?: string | null;
  eventDate: string;
  entryType: string;
  category: string;
  imageUrl?: string | null;
  externalUrl?: string | null;
  sourceApi?: string | null;
  externalId?: string | null;
  metadata?: string | null;
};

export type CreateTimelineEntryDto = Omit<CreateTimelineEntry, 'userId'>;