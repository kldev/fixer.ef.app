import { HttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { appTestProviders, http, loginResponse } from '../testing/test-providers';
import { Auth, hasRole, signedIn } from './auth';

const runGuard = (guard: ReturnType<typeof hasRole>) =>
  TestBed.runInInjectionContext(() =>
    guard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
  );

describe('Auth', () => {
  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({ providers: appTestProviders() });
  });

  afterEach(() => http().verify());

  async function signIn(role: Parameters<typeof loginResponse>[0], expiresAt?: string) {
    const auth = TestBed.inject(Auth);
    const session = firstValueFrom(auth.login('user', 'pass'));
    http().expectOne('/api/v1/auth/login').flush(loginResponse(role, expiresAt));
    return { auth, session: await session };
  }

  it('keeps the session in sessionStorage, so a reload stays signed in', async () => {
    const { auth, session } = await signIn('Technician');

    expect(session.role).toBe('Technician');
    expect(auth.signedIn()).toBe(true);
    expect(JSON.parse(sessionStorage.getItem('k-fixer.session') ?? '{}').accessToken).toBe(
      'token-Technician',
    );
  });

  it('adds the bearer token to API calls and ends the session on 401', async () => {
    const { auth } = await signIn('Resident');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const client = TestBed.inject(HttpClient);

    const call = firstValueFrom(client.get('/api/v1/my/maintenance-requests')).catch(
      () => 'failed',
    );
    const request = http().expectOne('/api/v1/my/maintenance-requests');
    expect(request.request.headers.get('Authorization')).toBe('Bearer token-Resident');
    request.flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(await call).toBe('failed');
    expect(auth.signedIn()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/login']);
  });

  it('treats an expired token as signed out', async () => {
    const { auth } = await signIn('Admin', '2000-01-01T00:00:00Z');

    expect(auth.token()).toBeNull();
    expect(runGuard(signedIn)).toBeInstanceOf(UrlTree);
  });

  it('lets a role onto its own pages only', async () => {
    await signIn('CompanyAdmin');

    expect(runGuard(hasRole('CompanyAdmin'))).toBe(true);
    expect(String(runGuard(hasRole('Admin')))).toBe('/');
  });
});
