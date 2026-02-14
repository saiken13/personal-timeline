/* eslint-disable react-refresh/only-export-components */

// src/context/AuthContext.tsx

import React, {
  createContext,
  useEffect,
  useState,
  type ReactNode,
} from 'react';

const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL || 'http://localhost:5104';

export type AuthProviderId = 'google';

export interface AuthUser {
  bio: string;
  phoneNumber: string;
  id: number;
  displayName: string;
  email: string;
  oauthProvider: string;
  profileImageUrl?: string;
}

interface AuthContextValue {
  user: AuthUser | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  error: string | null;
  loginWithProvider: (provider: AuthProviderId) => void;
  logout: () => Promise<void>;
}

// 👇 just create the context and export it
export const AuthContext = createContext<AuthContextValue | undefined>(
  undefined,
);

export const AuthProvider: React.FC<{ children: ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<AuthUser | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const load = async () => {
      try {
        setIsLoading(true);
        setError(null);

        const res = await fetch(`${API_BASE_URL}/auth/me`, {
          credentials: 'include',
        });

        if (res.status === 401) {
          setUser(null);
          return;
        }

        if (!res.ok) {
          throw new Error(`Failed to load auth user (${res.status})`);
        }

        const data: AuthUser = await res.json();
        setUser(data);
      } catch (err) {
        console.error('Failed to load /auth/me', err);
        setError(
          err instanceof Error ? err.message : 'Failed to load current user',
        );
        setUser(null);
      } finally {
        setIsLoading(false);
      }
    };

    load();
  }, []);

  const loginWithProvider = (provider: AuthProviderId) => {
    window.location.href = `${API_BASE_URL}/auth/${provider}/start`;
  };

  const logout = async () => {
    try {
      await fetch(`${API_BASE_URL}/auth/logout`, {
        method: 'POST',
        credentials: 'include',
      });
    } catch (err) {
      console.error('Logout failed', err);
    } finally {
      setUser(null);
      window.location.href = '/login';
    }
  };

  const value: AuthContextValue = {
    user,
    isAuthenticated: !!user,
    isLoading,
    error,
    loginWithProvider,
    logout,
  };

  return (
    <AuthContext.Provider value={value}>
      {children}
    </AuthContext.Provider>
  );
};
