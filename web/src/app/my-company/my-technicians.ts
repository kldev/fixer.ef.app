import { Component, inject } from '@angular/core';
import { CompanyTechniciansService } from '../api';
import { TechnicianList } from '../technicians/technician-list';

/** The company admin's technicians, the people requests are assigned to. */
@Component({
  selector: 'app-my-technicians',
  imports: [TechnicianList],
  template: `
    <h2>Technicians</h2>
    <app-technician-list [load]="load" heading="" />
  `,
})
export class MyTechnicians {
  private readonly api = inject(CompanyTechniciansService);

  protected readonly load = () => this.api.getMyCompanyTechnicians();
}
