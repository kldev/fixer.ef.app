import { Routes } from '@angular/router';
import { hasRole, signedIn, signedOut, toRoleHome } from './core/auth';
import { Shell } from './shell/shell';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Sign in · WeFix',
    canActivate: [signedOut],
    loadComponent: () => import('./login/login').then((m) => m.Login),
  },
  {
    path: '',
    component: Shell,
    canActivate: [signedIn],
    children: [
      { path: '', pathMatch: 'full', canActivate: [toRoleHome], children: [] },
      {
        path: 'companies',
        title: 'Companies · WeFix',
        canActivate: [hasRole('Admin')],
        loadComponent: () => import('./companies/companies').then((m) => m.Companies),
      },
      {
        path: 'companies/:companyId',
        title: 'Company · WeFix',
        canActivate: [hasRole('Admin')],
        loadComponent: () => import('./companies/company').then((m) => m.Company),
      },
      {
        path: 'company-requests',
        title: 'Maintenance requests · WeFix',
        canActivate: [hasRole('CompanyAdmin')],
        loadComponent: () => import('./requests/company-requests').then((m) => m.CompanyRequests),
      },
      {
        path: 'company-requests/:requestId',
        title: 'Maintenance request · WeFix',
        canActivate: [hasRole('CompanyAdmin')],
        loadComponent: () => import('./requests/company-request').then((m) => m.CompanyRequest),
      },
      {
        path: 'buildings',
        title: 'Buildings · WeFix',
        canActivate: [hasRole('CompanyAdmin')],
        loadComponent: () => import('./my-company/my-buildings').then((m) => m.MyBuildings),
      },
      {
        path: 'technicians',
        title: 'Technicians · WeFix',
        canActivate: [hasRole('CompanyAdmin')],
        loadComponent: () => import('./my-company/my-technicians').then((m) => m.MyTechnicians),
      },
      {
        path: 'tasks',
        title: 'My tasks · WeFix',
        canActivate: [hasRole('Technician')],
        loadComponent: () => import('./requests/assigned-requests').then((m) => m.AssignedRequests),
      },
      {
        path: 'my-requests',
        title: 'My requests · WeFix',
        canActivate: [hasRole('Resident')],
        loadComponent: () => import('./requests/my-requests').then((m) => m.MyRequests),
      },
      {
        path: 'my-requests/new',
        title: 'Report a problem · WeFix',
        canActivate: [hasRole('Resident')],
        loadComponent: () => import('./requests/report-request').then((m) => m.ReportRequest),
      },
      {
        path: 'my-requests/:requestId',
        title: 'My request · WeFix',
        canActivate: [hasRole('Resident')],
        loadComponent: () => import('./requests/my-request').then((m) => m.MyRequest),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
