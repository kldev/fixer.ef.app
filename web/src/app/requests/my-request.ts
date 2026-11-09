import { DatePipe } from '@angular/common';
import { Component, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormField, FormRoot, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { ClrFormsModule, ClrLoadingModule, ClrModalModule } from '@clr/angular';
import { ResidentMaintenanceRequestsService } from '../api';
import { ResidentRequestResponse } from '../api/model';
import { Action } from '../core/action';
import { fieldError, formError, sendToApi } from '../core/forms';
import { HumanizePipe, LabelClassPipe } from '../core/labels';
import { problemMessage } from '../core/problem';
import { ClarityForm } from '../shared/clarity-form';
import { ErrorAlert } from '../shared/error-alert';
import {
  RequestDraft,
  descriptionMaxLength,
  emptyRequest,
  requestSchema,
  trimmed,
} from './request-form';

/** A request the resident reported. While it is New they can still edit or withdraw it. */
@Component({
  selector: 'app-my-request',
  imports: [
    DatePipe,
    ClarityForm,
    FormField,
    FormRoot,
    RouterLink,
    ClrFormsModule,
    ClrLoadingModule,
    ClrModalModule,
    ErrorAlert,
    HumanizePipe,
    LabelClassPipe,
  ],
  templateUrl: './my-request.html',
})
export class MyRequest {
  private readonly api = inject(ResidentMaintenanceRequestsService);

  /** From the route. */
  readonly requestId = input.required<string>();

  protected readonly descriptionMaxLength = descriptionMaxLength;
  protected readonly problemMessage = problemMessage;
  protected readonly fieldError = fieldError;
  protected readonly formError = formError;

  protected readonly request = rxResource({
    params: () => this.requestId(),
    stream: ({ params }) => this.api.getMyMaintenanceRequest(params),
  });

  // --- Edit (New only) ---

  protected readonly editing = signal(false);
  protected readonly form = form(signal(emptyRequest), requestSchema, {
    submission: sendToApi(
      (draft: RequestDraft) => this.api.editMyMaintenanceRequest(this.requestId(), trimmed(draft)),
      (updated) => {
        this.request.set(updated);
        this.editing.set(false);
      },
    ),
  });

  protected startEditing(request: ResidentRequestResponse): void {
    this.form().reset({ title: request.title, description: request.description });
    this.editing.set(true);
  }

  // --- Withdraw (New only) ---

  protected readonly confirmWithdraw = signal(false);
  protected readonly withdraw = new Action();

  protected askToWithdraw(): void {
    this.withdraw.reset();
    this.confirmWithdraw.set(true);
  }

  protected withdrawRequest(): void {
    this.withdraw.run(this.api.withdrawMyMaintenanceRequest(this.requestId()), () => {
      this.confirmWithdraw.set(false);
      this.request.reload();
    });
  }
}
