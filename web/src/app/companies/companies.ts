import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ClrDatagridModule, ClrFormsModule } from '@clr/angular';
import { PlatformCompaniesService } from '../api';
import { CompanyResponse } from '../api/model';
import { PagedList, pageSizes } from '../core/paged-list';
import { ErrorAlert } from '../shared/error-alert';
import { SearchBox } from '../shared/search-box';
import { CompanyDialog } from './company-dialog';

@Component({
  selector: 'app-companies',
  imports: [
    DatePipe,
    RouterLink,
    ClrDatagridModule,
    ErrorAlert,
    ClrFormsModule,
    SearchBox,
    CompanyDialog,
  ],
  templateUrl: './companies.html',
})
export class Companies {
  private readonly api = inject(PlatformCompaniesService);
  private readonly router = inject(Router);

  protected readonly pageSizes = pageSizes;
  protected readonly search = signal('');
  /** '' any, 'true' active only, 'false' deactivated only - the value of the State select. */
  protected readonly active = signal('');
  private readonly filters = computed(() => ({ search: this.search(), active: this.active() }));

  protected readonly list = new PagedList(this.filters, ({ search, active }, page) =>
    this.api.getCompanies({
      ...page,
      search: search || undefined,
      active: active === '' ? undefined : active === 'true',
    }),
  );

  protected readonly registering = signal(false);

  /** A new company has no buildings yet - go straight to it to add them. */
  protected registered(company: CompanyResponse): void {
    void this.router.navigate(['/companies', company.companyId]);
  }
}
