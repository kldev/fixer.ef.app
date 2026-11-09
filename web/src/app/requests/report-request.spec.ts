import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { appTestProviders, http, settle } from '../testing/test-providers';
import { ReportRequest } from './report-request';

describe('ReportRequest', () => {
  beforeEach(() => TestBed.configureTestingModule({ providers: appTestProviders() }));

  afterEach(() => http().verify());

  async function render() {
    const fixture = TestBed.createComponent(ReportRequest);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const fill = (selector: string, value: string) => {
      const control = element.querySelector<HTMLInputElement | HTMLTextAreaElement>(selector)!;
      control.value = value;
      control.dispatchEvent(new Event('input'));
    };
    const send = async () => {
      element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
      await settle();
    };
    return { fixture, element, fill, send };
  }

  it('sends the trimmed text and opens the new request', async () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const { fill, send } = await render();
    fill('input', '  Leaking tap  ');
    fill('textarea', ' Under the kitchen sink ');

    await send();
    const request = http().expectOne('/api/v1/my/maintenance-requests');
    expect(request.request.body).toEqual({
      title: 'Leaking tap',
      description: 'Under the kitchen sink',
    });
    request.flush({ requestId: 'r-1' });
    await settle();

    expect(navigate).toHaveBeenCalledWith(['/my-requests', 'r-1']);
  });

  it('shows the API validation message under the field it is about', async () => {
    const { fixture, element, fill, send } = await render();
    fill('input', 'Leaking tap');
    fill('textarea', 'Under the sink');

    await send();
    http()
      .expectOne('/api/v1/my/maintenance-requests')
      .flush(
        { title: 'One or more validation errors occurred.', errors: { Title: ['Not unique.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await settle();
    await fixture.whenStable();

    const titleError = element.querySelector('clr-input-container clr-control-error');
    expect(titleError?.textContent).toContain('Not unique.');
    expect(element.querySelector('.alert-text')).toBeNull();
  });

  it('lays the form out vertically, the Clarity way', async () => {
    const { element } = await render();

    expect(element.querySelector('form')?.classList).toContain('clr-form');
    expect(element.querySelector('.clr-form-control')?.classList).toContain('clr-form-control');
    expect(element.querySelector('label')?.className).not.toContain('clr-col-md-2');
  });

  it('counts the description characters against the limit', async () => {
    const { fixture, element, fill } = await render();
    fill('textarea', 'abc');
    await fixture.whenStable();

    expect(element.querySelector('clr-control-helper')?.textContent).toContain('3 / 2000');
  });
});
