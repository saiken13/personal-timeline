
import { type User } from '../types/user';

const API_BASE = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5001';

export async function getCurrentUser(): Promise<User | null> {
  // TODO: implement real call: `${API_BASE}/api/auth/me`
  console.log('getCurrentUser stub called');
  return null;
}

export async function startOAuthLogin(provider: string): Promise<void> {
  // TODO: redirect to backend OAuth endpoint
  window.location.href = `${API_BASE}/auth/${provider}`;
}

export async function logoutUser(): Promise<void> {
  // TODO: call backend logout if needed
  console.log('logoutUser stub called');
}
