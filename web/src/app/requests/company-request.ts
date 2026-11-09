import { DatePipe } from '@angular/common';
import { Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormField, FormRoot, form, required, schema } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import {
  ClrFormsModule,
  ClrLoadingModule,
  ClrModalModule,
  ClrTimelineLayout,
  ClrTimelineModule,
  ClrTimelineStepState,
} from '@clr/angular';
import { Observable } from 'rxjs';
import { CompanyMaintenanceRequestsService, CompanyTechniciansService } from '../api';
import { GetCompanyRequestResponse, MaintenanceStatus } from '../api/model';
import { Action } from '../core/action';
import { fieldError, formError, sendToApi } from '../core/forms';
import { HumanizePipe, LabelClassPipe, priorities } from '../core/labels';
import { problemMessage } from '../core/problem';
import { ClarityForm } from '../shared/clarity-form';
import { ErrorAlert } from '../shared/error-alert';

/** A status change the company admin confirms in a dialog. */
type Transition = 'close' | 'reopen' | 'cancel';

const finished: readonly MaintenanceStatus[] = ['Closed', 'Cancelled'];

const transitions: Record<
  Transition,
  { title: string; text: string; button: string; danger: boolean }
> = {
  close: {
    title: 'Close this request?',
    text: 'The work is accepted and the request is finished. It cannot be changed afterwards.',
    button: 'Close request',
    danger: false,
  },
  reopen: {
    title: 'Reopen this request?',
    text: 'The work was not good enough. The same technician gets it back to start again.',
    button: 'Reopen',
    danger: false,
  },
  cancel: {
    title: 'Cancel this request?',
    text: 'Nobody will work on it any more. It cannot be changed afterwards.',
    button: 'Cancel request',
    danger: true,
  },
};

interface Assignment {
  technicianId: string;
}

const assignmentSchema = schema<Assignment>((assignment) =>
  required(assignment.technicianId, { message: 'Choose who does the work.' }),
);

/** One request of the company's buildings with its history; the company admin moves it along from here. */
@Component({
  selector: 'app-company-request',
  imports: [
    DatePipe,
    ClarityForm,
    FormField,
    FormRoot,
    RouterLink,
    ClrFormsModule,
    ClrLoadingModule,
    ClrModalModule,
    ClrTimelineModule,
    ErrorAlert,
    HumanizePipe,
    LabelClassPipe,
  ],
  templateUrl: './company-request.html',
})
export class CompanyRequest {
  private readonly api = inject(CompanyMaintenanceRequestsService);
  private readonly techniciansApi = inject(CompanyTechniciansService);

  /** From the route. */
  readonly requestId = input.required<string>();

  protected readonly priorities = priorities;
  protected readonly problemMessage = problemMessage;
  protected readonly fieldError = fieldError;
  protected readonly formError = formError;
  protected readonly timelineLayout = ClrTimelineLayout.VERTICAL;
  protected readonly done = ClrTimelineStepState.SUCCESS;
  protected readonly current = ClrTimelineStepState.CURRENT;

  protected readonly request = rxResource({
    params: () => this.requestId(),
    stream: ({ params }) => this.api.getCompanyMaintenanceRequest(params),
  });

  protected readonly isFinished = computed(
    () => this.request.hasValue() && finished.includes(this.request.value().status),
  );

  // --- Assign a technician (New only) ---

  protected readonly assigning = signal(false);
  /** Loaded the first time the dialog opens; only active technicians can be assigned. */
  protected readonly technicians = rxResource({
    params: () => (this.assigning() ? true : undefined),
    stream: () => this.techniciansApi.getMyCompanyTechnicians(),
  });
  protected readonly activeTechnicians = computed(() =>
    this.technicians.hasValue() ? this.technicians.value().filter((t) => t.isActive) : [],
  );
  protected readonly assignForm = form(signal<Assignment>({ technicianId: '' }), assignmentSchema, {
    submission: sendToApi(
      (body: Assignment) => this.api.assignTechnician(this.requestId(), body),
      () => {
        this.assigning.set(false);
        this.request.reload();
      },
    ),
  });

  protected openAssign(): void {
    this.assignForm().reset({ technicianId: '' });
    this.assigning.set(true);
  }

  // --- Priority (any request that is not finished) ---

  protected readonly priority = new Action();

  /** `value` is what the priority select holds - one of `priorities`. */
  protected changePriority(request: GetCompanyRequestResponse, value: string): void {
    const priority = priorities.find((p) => p === value);
    if (!priority || priority === request.priority) {
      return;
    }
    this.priority.run(
      this.api.changeMaintenanceRequestPriority(this.requestId(), { priority }),
      () => this.request.reload(),
    );
  }

  // --- Close / reopen (Completed) and cancel (not finished) ---

  protected readonly pending = signal<Transition | null>(null);
  protected readonly pendingText = computed(() => {
    const pending = this.pending();
    return pending ? transitions[pending] : null;
  });
  protected readonly transition = new Action();

  protected ask(transition: Transition): void {
    this.transition.reset();
    this.pending.set(transition);
  }

  protected confirm(): void {
    const pending = this.pending();
    if (!pending) {
      return;
    }
    const id = this.requestId();
    const calls: Record<Transition, () => Observable<void>> = {
      close: () => this.api.closeMaintenanceRequest(id),
      reopen: () => this.api.reopenMaintenanceRequest(id),
      cancel: () => this.api.cancelMaintenanceRequest(id),
    };
    this.transition.run(calls[pending](), () => {
      this.pending.set(null);
      this.request.reload();
    });
  }
}
