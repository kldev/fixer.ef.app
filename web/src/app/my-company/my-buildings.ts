import { Component, inject } from '@angular/core';
import { CompanyBuildingsService } from '../api';
import { BuildingList, BuildingSource } from '../buildings/building-list';

/** The company admin's own buildings: residents of these report requests. */
@Component({
  selector: 'app-my-buildings',
  imports: [BuildingList],
  template: `
    <h2>Buildings</h2>
    <app-building-list [source]="source" heading="" />
  `,
})
export class MyBuildings {
  private readonly api = inject(CompanyBuildingsService);

  protected readonly source: BuildingSource = {
    list: (query) => this.api.getMyCompanyBuildings(query),
    register: (body) => this.api.registerMyCompanyBuilding(body),
    update: (id, body) => this.api.updateMyCompanyBuilding(id, body),
  };
}
