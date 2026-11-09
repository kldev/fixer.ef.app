import { Component, computed, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { ClrDatagridModule } from '@clr/angular';
import { Observable } from 'rxjs';
import { GetTechniciansResponse } from '../api/model';
import { problemMessage } from '../core/problem';
import { ErrorAlert } from '../shared/error-alert';

/** Technicians of one company. The API returns them all at once, so the grid pages and sorts on its own. */
@Component({
  selector: 'app-technician-list',
  imports: [ClrDatagridModule, ErrorAlert],
  template: `
    @if (heading()) {
      <h3>{{ heading() }}</h3>
    }

    <app-error-alert [message]="error()" />

    <clr-datagrid [clrDgLoading]="technicians.isLoading()">
      <clr-dg-column [clrDgField]="'fullName'">Name</clr-dg-column>
      <clr-dg-column [clrDgField]="'email'">E-mail</clr-dg-column>
      <clr-dg-column>Status</clr-dg-column>

      <clr-dg-row *clrDgItems="let t of technicians.value() ?? []" [clrDgItem]="t">
        <clr-dg-cell>{{ t.fullName }}</clr-dg-cell>
        <clr-dg-cell>{{ t.email }}</clr-dg-cell>
        <clr-dg-cell>
          @if (t.isActive) {
            <span class="label label-success">Active</span>
          } @else {
            <span class="label">Inactive</span>
          }
        </clr-dg-cell>
      </clr-dg-row>

      <clr-dg-placeholder>No technicians yet.</clr-dg-placeholder>
      <clr-dg-footer>
        <clr-dg-pagination #pagination [clrDgPageSize]="20">
          {{ pagination.totalItems }} technicians
        </clr-dg-pagination>
      </clr-dg-footer>
    </clr-datagrid>
    <p class="muted">Only active technicians can be assigned to a request.</p>
  `,
})
export class TechnicianList {
  readonly load = input.required<() => Observable<GetTechniciansResponse[]>>();
  readonly heading = input('Technicians');

  protected readonly technicians = rxResource({
    params: () => this.load(),
    stream: ({ params }) => params(),
  });
  protected readonly error = computed(() => {
    const error = this.technicians.error();
    return error ? problemMessage(error) : null;
  });
}
