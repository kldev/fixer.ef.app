import { Component, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import {
  FormField,
  FormRoot,
  email,
  form,
  maxLength,
  required,
  schema,
} from '@angular/forms/signals';
import { ClrFormsModule, ClrLoadingModule, ClrModalModule } from '@clr/angular';
import { PlatformCompaniesService } from '../api';
import { CompanyResponse } from '../api/model';
import { fieldError, formError, sendToApi } from '../core/forms';
import { ClarityForm } from '../shared/clarity-form';
import { ErrorAlert } from '../shared/error-alert';

/** The same limits as Company in the domain; the API checks them again. */
const nameMaxLength = 100;
const taxIdMaxLength = 20;
const contactEmailMaxLength = 100;
const contactPhoneMaxLength = 20;

/** The dialog's fields; an empty contact means "none". */
interface CompanyDraft {
  name: string;
  taxId: string;
  contactEmail: string;
  contactPhone: string;
}

const companySchema = schema<CompanyDraft>((company) => {
  required(company.name, { message: 'Enter the company name.' });
  maxLength(company.name, nameMaxLength, { message: `At most ${nameMaxLength} characters.` });
  required(company.taxId, { message: 'Enter the tax ID.' });
  maxLength(company.taxId, taxIdMaxLength, { message: `At most ${taxIdMaxLength} characters.` });
  email(company.contactEmail, { message: 'This is not an e-mail address.' });
  maxLength(company.contactEmail, contactEmailMaxLength, {
    message: `At most ${contactEmailMaxLength} characters.`,
  });
  maxLength(company.contactPhone, contactPhoneMaxLength, {
    message: `At most ${contactPhoneMaxLength} characters.`,
  });
});

function draftOf(company: CompanyResponse | null): CompanyDraft {
  return {
    name: company?.name ?? '',
    taxId: company?.taxId ?? '',
    contactEmail: company?.contactEmail ?? '',
    contactPhone: company?.contactPhone ?? '',
  };
}

/** Register a company, or edit one when `company` is given. Emits the company as the API returned it. */
@Component({
  selector: 'app-company-dialog',
  imports: [
    ClarityForm,
    FormField,
    FormRoot,
    ClrFormsModule,
    ClrLoadingModule,
    ClrModalModule,
    ErrorAlert,
  ],
  templateUrl: './company-dialog.html',
})
export class CompanyDialog {
  private readonly api = inject(PlatformCompaniesService);

  readonly open = model(false);
  readonly company = input<CompanyResponse | null>(null);
  readonly saved = output<CompanyResponse>();

  protected readonly fieldError = fieldError;
  protected readonly formError = formError;

  protected readonly form = form(signal(draftOf(null)), companySchema, {
    submission: sendToApi(
      (draft: CompanyDraft) => {
        // An empty contact clears it (the API takes null for "none").
        const body = {
          name: draft.name.trim(),
          taxId: draft.taxId.trim(),
          contactEmail: draft.contactEmail.trim() || null,
          contactPhone: draft.contactPhone.trim() || null,
        };
        const company = this.company();
        return company
          ? this.api.updateCompany(company.companyId, body)
          : this.api.registerCompany(body);
      },
      (result) => {
        this.open.set(false);
        this.saved.emit(result);
      },
    ),
  });

  constructor() {
    // The parent opens the dialog (two-way `open`); every time it opens, it starts from the company as it is now
    // (or empty), without errors from the last attempt.
    effect(() => {
      if (this.open()) {
        const draft = draftOf(this.company());
        untracked(() => this.form().reset(draft));
      }
    });
  }
}
