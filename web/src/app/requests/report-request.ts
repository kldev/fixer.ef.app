import { Component, inject, signal } from '@angular/core';
import { FormField, FormRoot, form } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { ClrFormsModule, ClrLoadingModule } from '@clr/angular';
import { ResidentMaintenanceRequestsService } from '../api';
import { fieldError, formError, sendToApi } from '../core/forms';
import { ClarityForm } from '../shared/clarity-form';
import { ErrorAlert } from '../shared/error-alert';
import {
  RequestDraft,
  descriptionMaxLength,
  emptyRequest,
  requestSchema,
  trimmed,
} from './request-form';

@Component({
  selector: 'app-report-request',
  imports: [
    ClarityForm,
    FormRoot,
    FormField,
    RouterLink,
    ClrFormsModule,
    ClrLoadingModule,
    ErrorAlert,
  ],
  templateUrl: './report-request.html',
})
export class ReportRequest {
  private readonly api = inject(ResidentMaintenanceRequestsService);
  private readonly router = inject(Router);

  protected readonly descriptionMaxLength = descriptionMaxLength;
  protected readonly fieldError = fieldError;
  protected readonly formError = formError;

  protected readonly form = form(signal(emptyRequest), requestSchema, {
    submission: sendToApi(
      (draft: RequestDraft) => this.api.reportMaintenanceRequest(trimmed(draft)),
      (created) => void this.router.navigate(['/my-requests', created.requestId]),
    ),
  });
}
