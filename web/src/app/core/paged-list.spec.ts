import { signal } from '@angular/core';
import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { Page, PagedList, PageQuery } from './paged-list';

/** A list whose every load is a Subject the test answers by hand. */
function setUp() {
  const filters = signal({ search: '' });
  const calls: { filters: { search: string }; page: PageQuery; answer: Subject<Page<string>> }[] =
    [];
  const list = TestBed.runInInjectionContext(
    () =>
      new PagedList(filters, (f, page) => {
        const answer = new Subject<Page<string>>();
        calls.push({ filters: f, page, answer });
        return answer;
      }),
  );
  const last = () => calls[calls.length - 1];
  const answer = (items: string[], totalCount = items.length) => {
    last().answer.next({ items, totalCount });
    last().answer.complete();
  };
  return { filters, list, calls, last, answer };
}

describe('PagedList', () => {
  it('loads the first page and exposes its items and total', async () => {
    const { list, last, answer } = setUp();
    TestBed.tick();
    expect(last().page).toEqual({ page: 1, pageSize: 20 });
    expect(list.loading()).toBe(true);

    answer(['a', 'b'], 42);
    await TestBed.inject(ApplicationRef).whenStable();

    expect(list.items()).toEqual(['a', 'b']);
    expect(list.total()).toBe(42);
    expect(list.loading()).toBe(false);
  });

  it('goes back to page 1 when the filters change and keeps the old rows while loading', async () => {
    const { filters, list, last, answer } = setUp();
    TestBed.tick();
    answer(['a'], 100);
    await TestBed.inject(ApplicationRef).whenStable();

    list.refresh({ page: { current: 3, size: 50 } });
    TestBed.tick();
    expect(last().page).toEqual({ page: 3, pageSize: 50 });
    answer(['page 3'], 100);
    await TestBed.inject(ApplicationRef).whenStable();

    filters.set({ search: 'leak' });
    TestBed.tick();

    expect(last().filters).toEqual({ search: 'leak' });
    expect(last().page).toEqual({ page: 1, pageSize: 50 });
    expect(list.page()).toBe(1);
    expect(list.items()).toEqual(['page 3']);
    expect(list.total()).toBe(100);
  });

  it('turns a failed load into a message', async () => {
    const { list, last } = setUp();
    TestBed.tick();
    last().answer.error(new Error('boom'));
    await TestBed.inject(ApplicationRef).whenStable();

    expect(list.error()).toBe('Something went wrong. Try again.');
  });
});
