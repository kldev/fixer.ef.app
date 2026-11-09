import { DestroyRef, computed, inject, signal } from '@angular/core';
import { Observable, Subscription } from 'rxjs';
import { problemMessage } from './problem';

/**
 * One command sent to the API without a form (start work, withdraw, change priority...): tracks whether it is
 * running and why it failed. Create it in a field initializer - it stops a running call when the component goes
 * away. Forms use submitForm() instead.
 */
export class Action {
  private readonly running = signal<Subscription | null>(null);

  readonly busy = computed(() => this.running() !== null);
  readonly error = signal<string | null>(null);

  constructor() {
    inject(DestroyRef).onDestroy(() => this.running()?.unsubscribe());
  }

  reset(): void {
    this.error.set(null);
  }

  run<T>(call: Observable<T>, done: (result: T) => void): void {
    if (this.busy()) {
      return;
    }

    this.error.set(null);
    this.running.set(
      call.subscribe({
        next: (result) => {
          this.running.set(null);
          done(result);
        },
        error: (error: unknown) => {
          this.running.set(null);
          this.error.set(problemMessage(error));
        },
      }),
    );
  }
}
