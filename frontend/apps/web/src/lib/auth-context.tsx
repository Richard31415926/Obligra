"use client";

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type PropsWithChildren,
} from "react";
import { api } from "@/lib/api";
import type { AuthUser } from "@/lib/types";

const STORAGE_KEY = "obligra-auth";

type AuthState = {
  token: string;
  refreshToken: string;
  expiresAt: string;
  user: AuthUser;
};

type AuthContextValue = {
  state: AuthState | null;
  isLoading: boolean;
  login: (email: string, password: string) => Promise<AuthState>;
  logout: () => void;
  hasPermission: (permission: string) => boolean;
};

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: PropsWithChildren) {
  const [state, setState] = useState<AuthState | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;

    // Restore session state after the client mounts, where browser storage is available.
    queueMicrotask(() => {
      if (cancelled) {
        return;
      }

      const raw = window.localStorage.getItem(STORAGE_KEY);
      if (raw) {
        try {
          setState(JSON.parse(raw) as AuthState);
        } catch {
          window.localStorage.removeItem(STORAGE_KEY);
        }
      }

      setIsLoading(false);
    });

    return () => {
      cancelled = true;
    };
  }, []);

  const login = useCallback(async (email: string, password: string) => {
    const response = await api.login(email, password);

    const nextState: AuthState = {
      token: response.accessToken,
      refreshToken: response.refreshToken,
      expiresAt: response.expiresAt,
      user: response.user,
    };

    setState(nextState);
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify(nextState));

    return nextState;
  }, []);

  const logout = useCallback(() => {
    setState(null);
    window.localStorage.removeItem(STORAGE_KEY);
  }, []);

  // Use permission checks to shape the UI, not to replace API authorization.
  const hasPermission = useCallback(
    (permission: string) => {
      if (!state) {
        return false;
      }

      return state.user.permissions.includes(permission);
    },
    [state],
  );

  const value = useMemo<AuthContextValue>(
    () => ({ state, isLoading, login, logout, hasPermission }),
    [state, isLoading, login, logout, hasPermission],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const value = useContext(AuthContext);
  if (!value) {
    throw new Error("useAuth must be used inside AuthProvider");
  }

  return value;
}
