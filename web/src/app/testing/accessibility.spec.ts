import { Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import axe from 'axe-core';
import { Login } from '../login/login';
import { ReportRequest } from '../requests/report-request';
import { RequestFilters } from '../requests/request-filters';
import { ErrorAlert } from '../shared/error-alert';
import { appTestProviders, http, settle } from './test-providers';

/**
 * WCAG 2.x A/AA rules of axe-core on the rendered components (jsdom). Colour contrast needs a real layout and the
 * page landmarks a whole page: `npm run a11y` checks those in a browser against the running app.
 */
async function violations(element: HTMLElement): Promise<string[]> {
  const result = await axe.run(element, {
    runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'] },
    rules: { 'color-contrast': { enabled: false } },
  });
  return result.violations.map(
    (v) => `${v.id}: ${v.help} (${v.nodes.map((n) => n.target.join(' ')).join(', ')})`,
  );
}

async function render<T>(component: Type<T>, inputs: Record<string, unknown> = {}) {
  const fixture = TestBed.createComponent(component);
  for (const [name, value] of Object.entries(inputs)) {
    fixture.componentRef.setInput(name, value);
  }
  await settle();
  await fixture.whenStable();
  return fixture;
}

describe('Accessibility (axe-core, WCAG 2.x A/AA)', () => {
  beforeEach(() => TestBed.configureTestingModule({ providers: appTestProviders() }));

  it('finds a known violation (the check itself works)', async () => {
    const broken = document.createElement('div');
    broken.innerHTML = '<img src="x.png"><input type="text">';
    document.body.appendChild(broken);

    const found = await violations(broken);
    broken.remove();

    expect(found.map((v) => v.split(':')[0])).toEqual(
      expect.arrayContaining(['image-alt', 'label']),
    );
  });

  it('sign-in page, with the demo buttons and after a failed submit', async () => {
    const fixture = TestBed.createComponent(Login);
    await settle();
    http()
      .expectOne('/api/v1/auth/demo-accounts')
      .flush([{ role: 'Admin', userName: 'admin', fullName: 'Admin User', companyName: null }]);
    await settle();
    fixture.nativeElement.querySelector('button[type=submit]').click();
    await settle();
    await fixture.whenStable();

    expect(await violations(fixture.nativeElement)).toEqual([]);
  });

  it('report-a-problem form with errors shown', async () => {
    const fixture = await render(ReportRequest);
    fixture.nativeElement.querySelector('button[type=submit]').click();
    await settle();
    await fixture.whenStable();

    expect(await violations(fixture.nativeElement)).toEqual([]);
  });

  it('request filters with every option', async () => {
    const fixture = await render(RequestFilters, {
      buildings: [{ id: 'b1', name: 'North Tower' }],
      technicians: [{ id: 't1', name: 'Anna Bronze' }],
    });

    expect(await violations(fixture.nativeElement)).toEqual([]);
  });

  it('error alert', async () => {
    const fixture = await render(ErrorAlert, { message: 'The server cannot be reached.' });

    expect(await violations(fixture.nativeElement)).toEqual([]);
  });
});
