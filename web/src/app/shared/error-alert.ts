import { Component, booleanAttribute, input, output } from '@angular/core';
import { ClrAlertModule } from '@clr/angular';

/**
 * A danger alert for a failed load, command or form; renders nothing without a message. `closable` lets the user
 * dismiss it (for errors of an action that can simply be tried again) - the page clears the message on `closed`.
 */
@Component({
  selector: 'app-error-alert',
  imports: [ClrAlertModule],
  template: `
    @if (message(); as text) {
      <clr-alert
        clrAlertType="danger"
        [clrAlertClosable]="closable()"
        (clrAlertClosedChange)="closed.emit()"
      >
        <clr-alert-item>
          <span class="alert-text">{{ text }}</span>
        </clr-alert-item>
      </clr-alert>
    }
  `,
})
export class ErrorAlert {
  readonly message = input<string | null | undefined>(null);
  readonly closable = input(false, { transform: booleanAttribute });
  readonly closed = output();
}
