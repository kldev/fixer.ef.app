import { Directive, inject } from '@angular/core';
import { ClrFormLayout, LayoutService, MarkControlService } from '@clr/angular/forms/common';

/**
 * Clarity's vertical form layout for a Signal Form: `<form [formRoot]="form" appForm>`.
 *
 * It stands in for Clarity's `clrForm clrLayout="vertical"`: those give the containers their layout, but clrForm's
 * submit handler also calls `markAsTouched()` on every control's NgControl - which the Signal Forms interop control
 * (Angular 22, Clarity 18) does not have. Signal Forms marks the fields touched on submit itself, so this directive
 * provides only what the containers need.
 */
@Directive({
  selector: 'form[appForm]',
  providers: [LayoutService, MarkControlService],
  host: { class: 'clr-form' },
})
export class ClarityForm {
  constructor() {
    inject(LayoutService).layout = ClrFormLayout.VERTICAL;
  }
}
