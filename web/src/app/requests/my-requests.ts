import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ClrDatagridModule } from '@clr/angular';
import { ResidentMaintenanceRequestsService } from '../api';
import { HumanizePipe, LabelClassPipe } from '../core/labels';
import { PagedList, pageSizes } from '../core/paged-list';
import { ErrorAlert } from '../shared/error-alert';
import { RequestFilterValue, RequestFilters, noFilters, requestQuery } from './request-filters';

@Component({
  selector: 'app-my-requests',
  imports: [
    DatePipe,
    RouterLink,
    ClrDatagridModule,
    ErrorAlert,
    HumanizePipe,
    LabelClassPipe,
    RequestFilters,
  ],
  templateUrl: './my-requests.html',
})
export class MyRequests {
  private readonly api = inject(ResidentMaintenanceRequestsService);

  protected readonly pageSizes = pageSizes;
  protected readonly filters = signal<RequestFilterValue>(noFilters);

  protected readonly list = new PagedList(this.filters, (f, page) =>
    this.api.getMyMaintenanceRequests({ ...page, ...requestQuery(f) }),
  );
}
