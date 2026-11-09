import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { ListDemoAccountsResponse } from '../api/model';
import { appTestProviders, http, loginResponse, settle } from '../testing/test-providers';
import { Login } from './login';

const demoAccounts: ListDemoAccountsResponse[] = [
  { role: 'Admin', userName: 'admin', fullName: 'Admin User', companyName: null },
  { role: 'Technician', userName: 'anna@cme.com', fullName: 'Anna Bronze', companyName: 'Acme' },
];

describe('Login', () => {
  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({ providers: appTestProviders() });
  });

  afterEach(() => http().verify());

  async function render(demo: ListDemoAccountsResponse[] | 'off') {
    const fixture = TestBed.createComponent(Login);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    await settle();
    const list = http().expectOne('/api/v1/auth/demo-accounts');
    if (demo === 'off') {
      list.flush(
        { title: 'Demo sign-in is turned off.' },
        { status: 404, statusText: 'Not Found' },
      );
    } else {
      list.flush(demo);
    }
    await settle();
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement, navigate };
  }

  const buttons = (element: HTMLElement) =>
    [...element.querySelectorAll<HTMLButtonElement>('.demo-sign-in button')].map((b) =>
      b.textContent?.replace(/\s+/g, ' ').trim(),
    );

  it('offers one demo button per account the API lists', async () => {
    const { element } = await render(demoAccounts);

    expect(buttons(element)).toEqual(['Platform admin Admin User', 'Technician Anna Bronze, Acme']);
  });

  it('shows no demo buttons when demo sign-in is off', async () => {
    const { element } = await render('off');

    expect(element.querySelector('.demo-sign-in')).toBeNull();
  });

  it('signs in as a role with one click and goes to its home page', async () => {
    const { fixture, element, navigate } = await render(demoAccounts);

    element.querySelectorAll<HTMLButtonElement>('.demo-sign-in button')[1].click();
    const request = http().expectOne('/api/v1/auth/demo-login');
    expect(request.request.body).toEqual({ role: 'Technician' });
    request.flush(loginResponse('Technician'));
    await settle();
    await fixture.whenStable();

    expect(navigate).toHaveBeenCalledWith('/tasks');
  });

  it('asks for the missing fields without calling the API', async () => {
    const { fixture, element } = await render('off');

    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await settle();
    await fixture.whenStable();

    http().expectNone('/api/v1/auth/login');
    expect(element.textContent).toContain('Enter your e-mail or user name.');
    expect(element.textContent).toContain('Enter your password.');
  });

  it('shows why the API refused the credentials', async () => {
    const { fixture, element } = await render('off');
    for (const [selector, value] of [
      ['input[autocomplete=username]', 'victoria@cme.com'],
      ['input[autocomplete=current-password]', 'wrong'],
    ]) {
      const input = element.querySelector<HTMLInputElement>(selector)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    }

    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await settle();
    http()
      .expectOne('/api/v1/auth/login')
      .flush(
        { title: 'Invalid user name or password.' },
        { status: 401, statusText: 'Unauthorized' },
      );
    await settle();
    await fixture.whenStable();

    expect(element.querySelector('.alert-text')?.textContent).toContain(
      'Invalid user name or password.',
    );
  });
});
