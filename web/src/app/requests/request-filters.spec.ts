import { TestBed } from '@angular/core/testing';
import { RequestFilterValue, RequestFilters, noFilters, requestQuery } from './request-filters';

const wait = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms));

describe('RequestFilters', () => {
  async function render(withCompanyOptions = false) {
    const fixture = TestBed.createComponent(RequestFilters);
    if (withCompanyOptions) {
      fixture.componentRef.setInput('buildings', [{ id: 'b1', name: 'North Tower' }]);
      fixture.componentRef.setInput('technicians', [{ id: 't1', name: 'Anna Bronze' }]);
    }
    const changes: RequestFilterValue[] = [];
    fixture.componentInstance.changed.subscribe((value) => changes.push(value));
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    return { fixture, changes, element };
  }

  /** As a browser does: a new value, then `input` and `change`. */
  function type(element: HTMLElement, selector: string, value: string) {
    const control = element.querySelector<HTMLInputElement | HTMLSelectElement>(selector)!;
    control.value = value;
    control.dispatchEvent(new Event('input'));
    control.dispatchEvent(new Event('change'));
  }

  it('tells the page once, 300 ms after the last change, with the search trimmed', async () => {
    const { fixture, changes, element } = await render();

    type(element, 'input[type=search]', 'le');
    type(element, 'input[type=search]', ' leak ');
    type(element, 'select', 'InProgress');
    await wait(350);
    await fixture.whenStable();

    expect(changes).toEqual([{ ...noFilters, search: 'leak', status: 'InProgress' }]);
  });

  it('shows building, technician and assignment only with their options', async () => {
    const plain = await render();
    expect(plain.element.querySelectorAll('select').length).toBe(3);

    const company = await render(true);
    expect(company.element.querySelectorAll('select').length).toBe(6);
    expect(company.element.textContent).toContain('North Tower');
  });

  it('offers Clear filters only while a filter is set, and clears them all', async () => {
    const { fixture, changes, element } = await render();
    const clearButton = () =>
      [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Clear'));
    expect(clearButton()).toBeUndefined();

    type(element, 'select', 'New');
    await fixture.whenStable();
    clearButton()!.click();
    await wait(350);
    await fixture.whenStable();

    expect(clearButton()).toBeUndefined();
    expect(changes.at(-1)).toEqual(noFilters);
  });
});

describe('requestQuery', () => {
  it('leaves out what is not set', () => {
    expect(requestQuery({ ...noFilters, search: ' tap ', priority: 'High' })).toEqual({
      search: 'tap',
      status: undefined,
      priority: 'High',
      from: undefined,
      to: undefined,
      sort: undefined,
    });
  });
});
