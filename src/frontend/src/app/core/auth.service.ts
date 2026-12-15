import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { AuthResponse, Credentials } from './models';

const SESSION_KEY = 'equipment-scanner.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly session = signal<AuthResponse | null>(this.restore());
  private expiryTimer?: ReturnType<typeof setTimeout>;
  readonly user = computed(() => this.session()?.user ?? null);

  constructor() {
    this.scheduleExpiry();
  }

  login(credentials: Credentials) {
    return this.http
      .post<AuthResponse>('/api/auth/login', credentials)
      .pipe(tap((response) => this.save(response)));
  }
  register(credentials: Credentials) {
    return this.http
      .post<AuthResponse>('/api/auth/register', credentials)
      .pipe(tap((response) => this.save(response)));
  }
  token(): string | null {
    return this.isAuthenticated() ? this.session()!.accessToken : null;
  }
  isAuthenticated(): boolean {
    return !!this.session() && Date.parse(this.session()!.expiresAtUtc) > Date.now();
  }

  logout(expired = false): void {
    const returnUrl = this.router.url;
    clearTimeout(this.expiryTimer);
    this.session.set(null);
    try {
      sessionStorage.removeItem(SESSION_KEY);
    } catch {
      /* Browser storage can be disabled. */
    }
    void this.router.navigate(['/login'], {
      queryParams: expired ? { reason: 'expired', returnUrl } : {},
    });
  }

  private save(response: AuthResponse): void {
    this.session.set(response);
    try {
      sessionStorage.setItem(SESSION_KEY, JSON.stringify(response));
    } catch {
      /* Keep the current session in memory. */
    }
    this.scheduleExpiry();
  }

  private scheduleExpiry(): void {
    clearTimeout(this.expiryTimer);
    const session = this.session();
    if (session)
      this.expiryTimer = setTimeout(
        () => this.logout(true),
        Math.min(Date.parse(session.expiresAtUtc) - Date.now(), 2_147_483_647),
      );
  }

  private restore(): AuthResponse | null {
    try {
      const session = JSON.parse(
        sessionStorage.getItem(SESSION_KEY) ?? 'null',
      ) as AuthResponse | null;
      if (
        session &&
        typeof session.accessToken === 'string' &&
        session.accessToken.length > 0 &&
        Date.parse(session.expiresAtUtc) > Date.now() &&
        typeof session.user?.email === 'string' &&
        typeof session.user?.id === 'string'
      )
        return session;
      sessionStorage.removeItem(SESSION_KEY);
    } catch {
      /* Invalid or unavailable storage starts an anonymous session. */
    }
    return null;
  }
}
