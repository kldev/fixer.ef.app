import { ResourceRef, Signal, WritableSignal, computed, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { ClrDatagridStateInterface } from '@clr/angular';
import { Observable, tap } from 'rxjs';
import { problemMessage } from './problem';

/** Any PageResponseOf... of the API. */
export interface Page<T> {
  items: T[];
  totalCount: number;
}

export interface PageQuery {
  page: number;
  pageSize: number;
}

export const pageSizes = [10, 20, 50, 100];

/**
 * One server-paged Clarity datagrid on top of rxResource: the page is loaded again whenever the filters, the page
 * or the page size change, and a newer request cancels the one still running. A change of the filters goes back to
 * page 1 (the current page may not exist any more). While a page loads, the previous one stays on screen, so the
 * grid's paging does not jump.
 *
 * Create it in a field initializer (rxResource needs the injection context).
 */
export class PagedList<T, F> {
  /** Resets to 1 whenever the filters change. */
  readonly page: WritableSignal<number>;
  readonly pageSize = signal(20);

  readonly items: Signal<readonly T[]>;
  readonly total: Signal<number>;
  readonly loading: Signal<boolean>;
  readonly error: Signal<string | null>;

  private readonly resource: ResourceRef<Page<T> | undefined>;

  constructor(filters: Signal<F>, load: (filters: F, page: PageQuery) => Observable<Page<T>>) {
    this.page = linkedSignal({ source: filters, computation: () => 1 });
    // A resource's value is undefined while new params load; the grid shows the last page meanwhile.
    const lastPage = signal<Page<T> | undefined>(undefined);
    this.resource = rxResource({
      params: () => ({ filters: filters(), page: this.page(), pageSize: this.pageSize() }),
      stream: ({ params }) =>
        load(params.filters, { page: params.page, pageSize: params.pageSize }).pipe(
          tap((page) => lastPage.set(page)),
        ),
    });

    const resource = this.resource;
    this.items = computed(() => lastPage()?.items ?? []);
    this.total = computed(() => lastPage()?.totalCount ?? 0);
    this.loading = computed(() => resource.isLoading());
    this.error = computed(() => {
      const error = resource.error();
      return error ? problemMessage(error) : null;
    });
  }

  /** The datagrid asks for a page (clrDgRefresh): first render, paging, page size. */
  refresh(state: ClrDatagridStateInterface): void {
    this.page.set(state.page?.current ?? 1);
    this.pageSize.set(state.page?.size ?? this.pageSize());
  }

  /** The same page again, e.g. after an action changed one of its rows. */
  reload(): void {
    this.resource.reload();
  }
}
