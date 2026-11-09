import { FieldTree, FormSubmitOptions } from '@angular/forms/signals';
import { Observable, firstValueFrom } from 'rxjs';
import { submissionErrors } from './problem';

/**
 * The `submission` option of a Signal Form that sends it to the API: `form(model, schema, { submission:
 * sendToApi(...) })` and `<form [formRoot]="form">` in the template. On submit Signal Forms marks every field
 * touched and stops when a rule fails; otherwise `call` gets the form's value, `done` the API's answer. A failed
 * call comes back as submission errors on the fields (400 validation problem) or on the form. While the call runs,
 * `form().submitting()` is true.
 */
export function sendToApi<TModel, TResult>(
  call: (value: TModel) => Observable<TResult>,
  done: (result: TResult) => void,
): FormSubmitOptions<TModel, unknown> {
  return {
    action: async (field) => {
      try {
        done(await firstValueFrom(call(field().value() as TModel)));
        return undefined;
      } catch (error: unknown) {
        return submissionErrors(field as FieldTree<unknown>, error);
      }
    },
  };
}

/** The first message of the form's own errors (not its fields'), e.g. "The server cannot be reached." */
export function formError(form: FieldTree<unknown>): string | null {
  return form().errors()[0]?.message ?? null;
}

/** The first message of a field's errors (rules from the schema, or the API's after a submit). */
export function fieldError(field: FieldTree<unknown>): string | null {
  return field().errors()[0]?.message ?? null;
}
