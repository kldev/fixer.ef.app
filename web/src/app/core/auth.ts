import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { Service, computed, inject, signal } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Observable, catchError, map, throwError } from 'rxjs';
import { AuthService } from '../api';
import { LoginResponse, UserRole } from '../api/model';

const storageKey = 'k-fixer.session';

export interface Session {
  accessToken: string;
  expiresAt: string;
  role: UserRole;
  fullName: string;
}

/** Where each role lands after signing in. */
export const roleHome: Record<UserRole, string> = {
  Admin: '/companies',
  CompanyAdmin: '/company-requests',
  Technician: '/tasks',
  Resident: '/my-requests',
};

/**
 * The access token lives in sessionStorage: it survives a reload but not closing the tab, and the API has no
 * refresh token - when it expires the user signs in again.
 */
@Service()
export class Auth {
  private readonly api = inject(AuthService);
  private readonly state = signal<Session | null>(readStoredSession());

  readonly session = this.state.asReadonly();
  readonly signedIn = computed(() => this.state() !== null);

  login(username: string, password: string): Observable<Session> {
    return this.start(this.api.login({ username, password }));
  }

  /** Signs in as the demo account of a role, without a password (only where the API has DemoSignIn enabled). */
  demoLogin(role: UserRole): Observable<Session> {
    return this.start(this.api.demoLogin({ role }));
  }

  private start(response: Observable<LoginResponse>): Observable<Session> {
    return response.pipe(
      map((login) => toSession(login)),
      map((session) => {
        sessionStorage.setItem(storageKey, JSON.stringify(session));
        this.state.set(session);
        return session;
      }),
    );
  }

  logout(): void {
    sessionStorage.removeItem(storageKey);
    this.state.set(null);
  }

  /** The token, or null when there is none or it has expired. */
  token(): string | null {
    const session = this.state();
    if (session && isExpired(session)) {
      this.logout();
      return null;
    }
    return session?.accessToken ?? null;
  }
}

function toSession({ accessToken, expiresAt, role, fullName }: LoginResponse): Session {
  return { accessToken, expiresAt, role, fullName };
}

function isExpired(session: Session): boolean {
  return Date.parse(session.expiresAt) <= Date.now();
}

function readStoredSession(): Session | null {
  try {
    const raw = sessionStorage.getItem(storageKey);
    const session = raw ? (JSON.parse(raw) as Session) : null;
    return session && !isExpired(session) ? session : null;
  } catch {
    return null;
  }
}

/** Adds the bearer token to API calls; a 401 on any of them ends the session. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/')) {
    return next(request);
  }

  const auth = inject(Auth);
  const router = inject(Router);
  const token = auth.token();
  const authorized = token
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authorized).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401 && token) {
        auth.logout();
        void router.navigate(['/login']);
      }
      return throwError(() => error);
    }),
  );
};

export const signedIn: CanActivateFn = () =>
  inject(Auth).token() !== null || inject(Router).parseUrl('/login');

export const signedOut: CanActivateFn = () => {
  const session = inject(Auth).session();
  return session === null || inject(Router).parseUrl(roleHome[session.role]);
};

export const toRoleHome: CanActivateFn = () => {
  const session = inject(Auth).session();
  return inject(Router).parseUrl(session ? roleHome[session.role] : '/login');
};

/** The API checks the role too; this only keeps people off pages that would answer 403. */
export function hasRole(role: UserRole): CanActivateFn {
  return () => {
    const session = inject(Auth).session();
    return session?.role === role || inject(Router).parseUrl('/');
  };
}
