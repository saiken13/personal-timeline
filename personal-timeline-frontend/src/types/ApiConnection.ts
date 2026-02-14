// src/types/ApiConnection.ts

// All provider ids your UI knows about
export type ApiProviderId =
  | 'github'
  | 'spotify'
  | 'steam'
  | 'strava'
  | 'google';

// Optional alias if you ever want to use ApiProvider name
export type ApiProvider = ApiProviderId;

export interface ApiConnection {
  id: number;
  userId: number;
  provider: ApiProviderId;
  isActive: boolean;
  lastSyncAt?: string;
  tokenExpiresAt?: string;
  connectedAt?: string | null; 
  settings?: Record<string, unknown>;
}
