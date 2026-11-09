import { DatePipe } from '@angular/common';
import { Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { PlatformCompaniesService, PlatformCompanyBuildingsService } from '../api';
import { BuildingList, BuildingSource } from '../buildings/building-list';
import { problemMessage } from '../core/problem';
import { ErrorAlert } from '../shared/error-alert';
import { TechnicianList } from '../technicians/technician-list';
import { CompanyDialog } from './company-dialog';

/** One company for the platform admin: its details, buildings and technicians. */
@Component({
  selector: 'app-company',
  imports: [DatePipe, RouterLink, ErrorAlert, BuildingList, TechnicianList, CompanyDialog],
  templateUrl: './company.html',
})
export class Company {
  private readonly api = inject(PlatformCompaniesService);
  private readonly buildingsApi = inject(PlatformCompanyBuildingsService);

  /** From the route. */
  readonly companyId = input.required<string>();

  protected readonly problemMessage = problemMessage;
  protected readonly editing = signal(false);

  protected readonly company = rxResource({
    params: () => this.companyId(),
    stream: ({ params }) => this.api.getCompany(params),
  });

  protected readonly buildings = computed<BuildingSource>(() => {
    const id = this.companyId();
    return {
      list: (query) => this.buildingsApi.getCompanyBuildings(id, query),
      register: (body) => this.buildingsApi.registerCompanyBuilding(id, body),
      update: (buildingId, body) => this.buildingsApi.updateCompanyBuilding(id, buildingId, body),
    };
  });

  protected readonly technicians = computed(() => {
    const id = this.companyId();
    return () => this.api.getCompanyTechnicians(id);
  });
}
