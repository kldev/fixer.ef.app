import { maxLength, required, schema } from '@angular/forms/signals';

/** The same limits as MaintenanceRequest in the domain; the API checks them again. */
export const titleMaxLength = 200;
export const descriptionMaxLength = 2000;
export const resolutionNoteMaxLength = 2000;

/** Title and description of a request, as reported and as edited by the resident. */
export interface RequestDraft {
  title: string;
  description: string;
}

export const emptyRequest: RequestDraft = { title: '', description: '' };

export const requestSchema = schema<RequestDraft>((draft) => {
  required(draft.title, { message: 'Give the problem a short title.' });
  maxLength(draft.title, titleMaxLength, {
    message: `At most ${titleMaxLength} characters.`,
  });
  required(draft.description, { message: 'Describe the problem.' });
  maxLength(draft.description, descriptionMaxLength, {
    message: `At most ${descriptionMaxLength} characters.`,
  });
});

/** What the API gets: the resident's text without stray spaces around it. */
export function trimmed(draft: RequestDraft): RequestDraft {
  return { title: draft.title.trim(), description: draft.description.trim() };
}
