import { HttpErrorResponse } from '@angular/common/http';
import { FieldTree, ValidationError } from '@angular/forms/signals';

/** A resource wraps errors that are not Error instances; the HTTP error is then its cause. */
function unwrap(error: unknown): unknown {
  if (!(error instanceof HttpErrorResponse) && error instanceof Error && error.cause) {
    return error.cause;
  }
  return error;
}

/** The API answers errors as RFC 9457 problem details; the title is written for people. */
export function problemMessage(error: unknown): string {
  const cause = unwrap(error);
  if (cause instanceof HttpErrorResponse) {
    const title = (cause.error as { title?: unknown } | null)?.title;
    if (typeof title === 'string' && title) {
      return title;
    }
    if (cause.status === 0) {
      return 'The server cannot be reached.';
    }
    if (cause.status === 404) {
      return 'It does not exist or you cannot see it.';
    }
  }
  return 'Something went wrong. Try again.';
}

export function isNotFound(error: unknown): boolean {
  const cause = unwrap(error);
  return cause instanceof HttpErrorResponse && cause.status === 404;
}

/**
 * Turns a failed API call into Signal Forms submission errors: the field errors of a 400 validation problem go onto
 * the matching fields ("Title" from the API is the `title` field), anything else becomes one error on the form
 * itself (shown by FormAlert). Submission errors clear as soon as the user edits the field.
 */
export function submissionErrors(
  form: FieldTree<unknown>,
  error: unknown,
): ValidationError.WithOptionalFieldTree[] {
  const cause = unwrap(error);
  if (cause instanceof HttpErrorResponse && cause.status === 400) {
    const fields = form as unknown as Record<string, FieldTree<unknown> | undefined>;
    const errors = (cause.error as { errors?: Record<string, string[]> } | null)?.errors ?? {};
    const onFields = Object.entries(errors).flatMap(([name, messages]) => {
      const field = fields[name.charAt(0).toLowerCase() + name.slice(1)];
      return field && messages.length
        ? [{ kind: 'server', message: messages.join(' '), fieldTree: field }]
        : [];
    });
    if (onFields.length > 0) {
      return onFields;
    }
  }
  return [{ kind: 'server', message: problemMessage(error) }];
}
