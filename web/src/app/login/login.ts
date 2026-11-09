import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormField, FormRoot, form, maxLength, required, schema } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { ClrFormsModule, ClrLoadingModule } from '@clr/angular';
import { catchError, of } from 'rxjs';
import { AuthService } from '../api';
import { UserRole } from '../api/model';
import { Action } from '../core/action';
import { Auth, Session, roleHome } from '../core/auth';
import { fieldError, formError, sendToApi } from '../core/forms';
import { roleName } from '../core/labels';
import { ClarityForm } from '../shared/clarity-form';
import { ErrorAlert } from '../shared/error-alert';

interface Credentials {
  username: string;
  password: string;
}

/** The API's limits: 100 for the user name, 200 for the password. */
const credentialsSchema = schema<Credentials>((credentials) => {
  required(credentials.username, { message: 'Enter your e-mail or user name.' });
  maxLength(credentials.username, 100, { message: 'At most 100 characters.' });
  required(credentials.password, { message: 'Enter your password.' });
  maxLength(credentials.password, 200, { message: 'At most 200 characters.' });
});

@Component({
  selector: 'app-login',
  imports: [ClarityForm, FormField, FormRoot, ClrFormsModule, ClrLoadingModule, ErrorAlert],
  templateUrl: './login.html',
})
export class Login {
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);
  private readonly authApi = inject(AuthService);

  protected readonly fieldError = fieldError;
  protected readonly formError = formError;

  protected readonly form = form(
    signal<Credentials>({ username: '', password: '' }),
    credentialsSchema,
    {
      submission: sendToApi(
        ({ username, password }: Credentials) => this.auth.login(username, password),
        (session) => this.goHome(session),
      ),
    },
  );

  // --- Demo sign-in (only where the API has DemoSignIn enabled) ---

  /** The API answers 404 when demo sign-in is off: then there are no buttons. */
  private readonly demoAccounts = rxResource({
    stream: () => this.authApi.listDemoAccounts().pipe(catchError(() => of([]))),
  });
  protected readonly demoButtons = computed(() =>
    (this.demoAccounts.value() ?? []).map((account) => ({
      role: account.role,
      label: roleName(account.role),
      who: account.companyName ? `${account.fullName}, ${account.companyName}` : account.fullName,
    })),
  );
  protected readonly demoRole = signal<UserRole | null>(null);
  protected readonly demo = new Action();

  protected signInAs(role: UserRole): void {
    this.demoRole.set(role);
    this.demo.run(this.auth.demoLogin(role), (session) => this.goHome(session));
  }

  private goHome(session: Session): void {
    void this.router.navigateByUrl(roleHome[session.role]);
  }
}
