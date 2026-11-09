import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { EnvironmentProviders, Provider } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { LoginResponse, UserRole } from '../api/model';
import { authInterceptor } from '../core/auth';

/** HTTP through the app's interceptor, answered by HttpTestingController; a router without routes. */
export function appTestProviders(): (Provider | EnvironmentProviders)[] {
  return [
    provideHttpClient(withInterceptors([authInterceptor])),
    provideHttpClientTesting(),
    provideRouter([]),
  ];
}

export const http = () => TestBed.inject(HttpTestingController);

export function loginResponse(role: UserRole, expiresAt = '2999-01-01T00:00:00Z'): LoginResponse {
  return {
    accessToken: `token-${role}`,
    expiresAt,
    userId: '00000000-0000-0000-0000-000000000001',
    role,
    fullName: `Demo ${role}`,
    companyId: null,
  };
}

/** Lets pending signal effects, resources and promise callbacks run. */
export async function settle(): Promise<void> {
  TestBed.tick();
  await new Promise((resolve) => setTimeout(resolve));
  TestBed.tick();
}
