import { Component, computed, input, signal } from '@angular/core';
import { outputFromObservable, toObservable } from '@angular/core/rxjs-interop';
import { FormField, form } from '@angular/forms/signals';
import { ClrFormsModule } from '@clr/angular';
import { debounceTime, distinctUntilChanged, map, skip } from 'rxjs';
import { MaintenancePriority, MaintenanceStatus, RequestSort } from '../api/model';
import { HumanizePipe, priorities, statuses } from '../core/labels';

export interface FilterOption {
  id: string;
  name: string;
}

export type Assignment = '' | 'assigned' | 'unassigned';

/** What the filter bar holds; '' means "any". */
export interface RequestFilterValue {
  search: string;
  status: MaintenanceStatus | '';
  priority: MaintenancePriority | '';
  from: string;
  to: string;
  sort: NonNullable<RequestSort> | '';
  buildingId: string;
  technicianId: string;
  assignment: Assignment;
}

export const noFilters: RequestFilterValue = {
  search: '',
  status: '',
  priority: '',
  from: '',
  to: '',
  sort: '',
  buildingId: '',
  technicianId: '',
  assignment: '',
};

/** The query parameters every request list takes; '' becomes "left out". */
export function requestQuery(f: RequestFilterValue) {
  return {
    search: f.search.trim() || undefined,
    status: f.status || undefined,
    priority: f.priority || undefined,
    from: f.from || undefined,
    to: f.to || undefined,
    sort: f.sort || undefined,
  };
}

const sameFilters = (a: RequestFilterValue, b: RequestFilterValue) =>
  (Object.keys(a) as (keyof RequestFilterValue)[]).every((key) => a[key] === b[key]);

/** "Newest" is what the API does without a sort, so the list offers the others. */
const sortOptions: readonly { value: NonNullable<RequestSort>; label: string }[] = [
  { value: 'Oldest', label: 'Oldest first' },
  { value: 'Priority', label: 'Most urgent first' },
  { value: 'RecentlyChanged', label: 'Recently changed' },
];

/**
 * Filter bar of the request lists: search, status, priority, report period and order; building, technician and
 * assignment only where the page passes their options (company admin). The controls are a Signal Form over one
 * model; the page hears about a change 300 ms after the last one, so typing in the search does not fire a request
 * per key.
 */
@Component({
  selector: 'app-request-filters',
  imports: [FormField, ClrFormsModule, HumanizePipe],
  templateUrl: './request-filters.html',
})
export class RequestFilters {
  readonly buildings = input<readonly FilterOption[] | null>(null);
  readonly technicians = input<readonly FilterOption[] | null>(null);

  protected readonly statuses = statuses;
  protected readonly priorities = priorities;
  protected readonly sortOptions = sortOptions;

  private readonly model = signal<RequestFilterValue>(noFilters);
  protected readonly filters = form(this.model);
  protected readonly anyFilter = computed(() => !sameFilters(this.model(), noFilters));

  readonly changed = outputFromObservable(
    toObservable(this.model).pipe(
      skip(1),
      debounceTime(300),
      map((value) => ({ ...value, search: value.search.trim() })),
      distinctUntilChanged(sameFilters),
    ),
  );

  protected clear(): void {
    this.filters().reset(noFilters);
  }
}
