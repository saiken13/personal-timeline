// src/services/apiService.ts
import axios from 'axios';
import type { ApiConnection, ApiProviderId } from '../types/ApiConnection';

const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL || 'http://localhost:5104';

export const api = axios.create({
  baseURL: API_BASE_URL,
  withCredentials: true,
});

// Fetch connections for the *current* logged-in user (cookie-based)
export async function fetchConnections(): Promise<ApiConnection[]> {
  const res = await fetch(`${API_BASE_URL}/api/connections`, {
    credentials: 'include',
  });

  if (!res.ok) {
    throw new Error('Failed to fetch connections');
  }

  return res.json();
}

// Toggle connection for current user + provider
export async function toggleConnection(
  provider: ApiProviderId,
): Promise<{ connection: ApiConnection | null }> {
  const res = await fetch(
    `${API_BASE_URL}/api/connections/toggle?provider=${provider}`,
    {
      method: 'POST',
      credentials: 'include',
    },
  );

  if (!res.ok) {
    throw new Error('Failed to toggle connection');
  }

  return res.json();
}

// Trigger sync for current user + provider
export async function syncConnection(
  provider: ApiProviderId,
): Promise<void> {
  const res = await fetch(
    `${API_BASE_URL}/api/connections/sync?provider=${provider}`,
    {
      method: 'POST',
      credentials: 'include',
    },
  );

  if (!res.ok) {
    throw new Error('Failed to sync connection');
  }
}

export interface UpdateProfilePayload {
  displayName: string;
  phoneNumber?: string;
  bio?: string;
  profileImageUrl?: string;
}

export const updateProfile = async (payload: UpdateProfilePayload) => {
  const res = await api.put('/auth/me', payload);
  return res.data;
};
