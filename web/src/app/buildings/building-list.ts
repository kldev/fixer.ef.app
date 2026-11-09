import { DatePipe } from '@angular/common';
import { Component, computed, input, signal } from '@angular/core';
import { FormField, FormRoot, form, maxLength, required, schema } from '@angular/forms/signals';
import { ClrDatagridModule, ClrFormsModule, ClrLoadingModule, ClrModalModule } from '@clr/angular';
import { Observable } from 'rxjs';
import { BuildingRequest, BuildingResponse } from '../api/model';
import { fieldError, formError, sendToApi } from '../core/forms';
import { Page, PagedList, PageQuery, pageSizes } from '../core/paged-list';
import { ClarityForm } from '../shared/clarity-form';
import { ErrorAlert } from '../shared/error-alert';
import { SearchBox } from '../shared/search-box';

/** The same limits as Building in the domain; the API checks them again. */
export const buildingNameMaxLength = 150;
export const buildingAddressMaxLength = 200;

/**
 * Where the buildings come from: the platform admin works on any company's buildings, the company admin on their
 * own - the same list and dialog, different endpoints.
 */
export interface BuildingSource {
  list(query: PageQuery & { search?: string }): Observable<Page<BuildingResponse>>;
  register(body: BuildingRequest): Observable<BuildingResponse>;
  update(buildingId: string, body: BuildingRequest): Observable<BuildingResponse>;
}

const buildingSchema = schema<BuildingRequest>((building) => {
  required(building.name, { message: 'Give the building a name.' });
  maxLength(building.name, buildingNameMaxLength, {
    message: `At most ${buildingNameMaxLength} characters.`,
  });
  required(building.address, { message: 'Enter the address.' });
  maxLength(building.address, buildingAddressMaxLength, {
    message: `At most ${buildingAddressMaxLength} characters.`,
  });
});

/** Buildings of one company with search, paging, and a dialog to add or edit one. */
@Component({
  selector: 'app-building-list',
  imports: [
    DatePipe,
    ClarityForm,
    FormField,
    FormRoot,
    ClrDatagridModule,
    ClrFormsModule,
    ClrLoadingModule,
    ClrModalModule,
    ErrorAlert,
    SearchBox,
  ],
  templateUrl: './building-list.html',
})
export class BuildingList {
  readonly source = input.required<BuildingSource>();
  /** Section heading on the company page; empty on a page of its own, which has its own title. */
  readonly heading = input('Buildings');

  protected readonly pageSizes = pageSizes;
  protected readonly fieldError = fieldError;
  protected readonly formError = formError;

  protected readonly search = signal('');
  private readonly filters = computed(() => ({ source: this.source(), search: this.search() }));
  protected readonly list = new PagedList(this.filters, ({ source, search }, page) =>
    source.list({ ...page, search: search || undefined }),
  );

  // --- Add / edit dialog ---

  protected readonly dialogOpen = signal(false);
  /** The building being edited; null while adding a new one. */
  protected readonly editing = signal<BuildingResponse | null>(null);
  protected readonly form = form(
    signal<BuildingRequest>({ name: '', address: '' }),
    buildingSchema,
    {
      submission: sendToApi(
        (value: BuildingRequest) => {
          const body = { name: value.name.trim(), address: value.address.trim() };
          const editing = this.editing();
          return editing
            ? this.source().update(editing.buildingId, body)
            : this.source().register(body);
        },
        () => {
          this.dialogOpen.set(false);
          this.list.reload();
        },
      ),
    },
  );

  protected openAdd(): void {
    this.open(null);
  }

  protected openEdit(building: BuildingResponse): void {
    this.open(building);
  }

  private open(building: BuildingResponse | null): void {
    this.editing.set(building);
    this.form().reset({ name: building?.name ?? '', address: building?.address ?? '' });
    this.dialogOpen.set(true);
  }
}
