import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ClrDropdownModule, ClrIcon, ClrLayoutModule } from '@clr/angular';
import { UserRole } from '../api/model';
import { Auth } from '../core/auth';
import { RoleNamePipe } from '../core/labels';

interface NavItem {
  path: string;
  label: string;
  icon: string;
}

const navigation: Record<UserRole, NavItem[]> = {
  Admin: [{ path: '/companies', label: 'Companies', icon: 'organization' }],
  CompanyAdmin: [
    { path: '/company-requests', label: 'Maintenance requests', icon: 'tasks' },
    { path: '/buildings', label: 'Buildings', icon: 'building' },
    { path: '/technicians', label: 'Technicians', icon: 'wrench' },
  ],
  Technician: [{ path: '/tasks', label: 'My tasks', icon: 'wrench' }],
  Resident: [{ path: '/my-requests', label: 'My requests', icon: 'building' }],
};

@Component({
  selector: 'app-shell',
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    ClrLayoutModule,
    ClrDropdownModule,
    ClrIcon,
    RoleNamePipe,
  ],
  templateUrl: './shell.html',
})
export class Shell {
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);

  protected readonly session = this.auth.session;
  protected readonly nav = computed(() => {
    const session = this.session();
    return session ? navigation[session.role] : [];
  });

  protected logout(): void {
    this.auth.logout();
    void this.router.navigateByUrl('/login');
  }
}
