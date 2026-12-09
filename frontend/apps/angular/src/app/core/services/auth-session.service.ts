import { Injectable, computed, signal } from '@angular/core';
import { AuthResponse, AuthUser } from '../models/api.models';

export interface AuthSession {
  token: string;
  refreshToken: string;
  expiresAt: string;
  user: AuthUser;
}

const STORAGE_KEY = 'obligra-angular-auth';

@Injectable({ providedIn: 'root' })
export class AuthSessionService {
  // Restore the browser session and expose read-only signals to the application shell.
  private readonly sessionState = signal<AuthSession | null>(this.restore());

  readonly session = this.sessionState.asReadonly();
  readonly user = computed(() => this.sessionState()?.user ?? null);
  readonly isAuthenticated = computed(() => {
    const session = this.sessionState();
    return session !== null && new Date(session.expiresAt).getTime() > Date.now();
  });

  establish(response: AuthResponse): void {
    const session: AuthSession = {
      token: response.accessToken,
      refreshToken: response.refreshToken,
      expiresAt: response.expiresAt,
      user: response.user,
    };

    localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    this.sessionState.set(session);
  }

  clear(): void {
    localStorage.removeItem(STORAGE_KEY);
    this.sessionState.set(null);
  }

  // The UI uses permissions to display actions; authorization still happens on the server.
  hasPermission(permission: string): boolean {
    return this.user()?.permissions.includes(permission) ?? false;
  }

  // Discard invalid or expired local state instead of booting into a stale session.
  private restore(): AuthSession | null {
    if (typeof localStorage === 'undefined') {
      return null;
    }

    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) {
      return null;
    }

    try {
      const session = JSON.parse(raw) as AuthSession;
      if (new Date(session.expiresAt).getTime() <= Date.now()) {
        localStorage.removeItem(STORAGE_KEY);
        return null;
      }
      return session;
    } catch {
      localStorage.removeItem(STORAGE_KEY);
      return null;
    }
  }
}

