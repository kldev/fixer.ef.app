import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormField, FormRoot, form, maxLength, required, schema } from '@angular/forms/signals';
import { ClrDatagridModule, ClrFormsModule, ClrLoadingModule, ClrModalModule } from '@clr/angular';
import { TechnicianAssignedRequestsService } from '../api';
import { GetAssignedRequestsResponse, MaintenanceStatus } from '../api/model';
import { Action } from '../core/action';
import { fieldError, formError, sendToApi } from '../core/forms';
import { HumanizePipe, LabelClassPipe } from '../core/labels';
import { PagedList, pageSizes } from '../core/paged-list';
import { ClarityForm } from '../shared/clarity-form';
import { ErrorAlert } from '../shared/error-alert';
import { resolutionNoteMaxLength } from './request-form';
import { RequestFilterValue, RequestFilters, noFilters, requestQuery } from './request-filters';

/** Statuses in which the technician can start work: first time, or again after the admin reopened it. */
const startable: readonly MaintenanceStatus[] = ['Assigned', 'Reopened'];

/** The technician's report on the request they finish. */
interface CompletedWork {
  requestId: string;
  resolutionNote: string;
}

const completedWorkSchema = schema<CompletedWork>((work) => {
  required(work.resolutionNote, { message: 'Describe the work you did.' });
  maxLength(work.resolutionNote, resolutionNoteMaxLength, {
    message: `At most ${resolutionNoteMaxLength} characters.`,
  });
});

@Component({
  selector: 'app-assigned-requests',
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
    HumanizePipe,
    LabelClassPipe,
    RequestFilters,
  ],
  templateUrl: './assigned-requests.html',
})
export class AssignedRequests {
  private readonly api = inject(TechnicianAssignedRequestsService);

  protected readonly pageSizes = pageSizes;
  protected readonly fieldError = fieldError;
  protected readonly formError = formError;
  protected readonly filters = signal<RequestFilterValue>(noFilters);

  protected readonly list = new PagedList(this.filters, (f, page) =>
    this.api.getMyAssignedRequests({ ...page, ...requestQuery(f) }),
  );

  protected canStart(request: GetAssignedRequestsResponse): boolean {
    return startable.includes(request.status);
  }

  // --- Start work ---

  /** The row being started, so only its button spins. */
  protected readonly starting = signal<string | null>(null);
  protected readonly start = new Action();

  protected startWork(request: GetAssignedRequestsResponse): void {
    this.starting.set(request.requestId);
    this.start.run(this.api.startWorkOnRequest(request.requestId), () => {
      this.starting.set(null);
      this.list.reload();
    });
  }

  // --- Complete work ---

  protected readonly completing = signal<GetAssignedRequestsResponse | null>(null);
  protected readonly completeForm = form(
    signal<CompletedWork>({ requestId: '', resolutionNote: '' }),
    completedWorkSchema,
    {
      submission: sendToApi(
        ({ requestId, resolutionNote }: CompletedWork) =>
          this.api.completeWorkOnRequest(requestId, { resolutionNote: resolutionNote.trim() }),
        () => {
          this.completing.set(null);
          this.list.reload();
        },
      ),
    },
  );

  protected openComplete(request: GetAssignedRequestsResponse): void {
    this.completeForm().reset({ requestId: request.requestId, resolutionNote: '' });
    this.completing.set(request);
  }
}
