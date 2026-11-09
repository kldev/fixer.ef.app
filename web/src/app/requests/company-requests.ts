import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ClrDatagridModule } from '@clr/angular';
import { map } from 'rxjs';
import {
  CompanyBuildingsService,
  CompanyMaintenanceRequestsService,
  CompanyTechniciansService,
} from '../api';
import { HumanizePipe, LabelClassPipe } from '../core/labels';
import { PagedList, pageSizes } from '../core/paged-list';
import { ErrorAlert } from '../shared/error-alert';
import { RequestFilterValue, RequestFilters, noFilters, requestQuery } from './request-filters';

@Component({
  selector: 'app-company-requests',
  imports: [
    DatePipe,
    RouterLink,
    ClrDatagridModule,
    ErrorAlert,
    HumanizePipe,
    LabelClassPipe,
    RequestFilters,
  ],
  templateUrl: './company-requests.html',
})
export class CompanyRequests {
  private readonly api = inject(CompanyMaintenanceRequestsService);

  protected readonly pageSizes = pageSizes;
  protected readonly filters = signal<RequestFilterValue>(noFilters);

  /** Options of the building and technician filters (a company has at most a few dozen of each). */
  protected readonly buildings = toSignal(
    inject(CompanyBuildingsService)
      .getMyCompanyBuildings({ pageSize: 100 })
      .pipe(map((page) => page.items.map((b) => ({ id: b.buildingId, name: b.name })))),
    { initialValue: null },
  );
  protected readonly technicians = toSignal(
    inject(CompanyTechniciansService)
      .getMyCompanyTechnicians()
      .pipe(map((list) => list.map((t) => ({ id: t.technicianId, name: t.fullName })))),
    { initialValue: null },
  );

  protected readonly list = new PagedList(this.filters, (f, page) =>
    this.api.getCompanyMaintenanceRequests({
      ...page,
      ...requestQuery(f),
      buildingId: f.buildingId || undefined,
      technicianId: f.technicianId || undefined,
      unassigned: f.assignment ? f.assignment === 'unassigned' : undefined,
    }),
  );
}
