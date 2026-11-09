import { Component, input, signal } from '@angular/core';
import { outputFromObservable, toObservable } from '@angular/core/rxjs-interop';
import { ClrFormsModule } from '@clr/angular';
import { debounceTime, distinctUntilChanged, map, skip } from 'rxjs';

/** Text filter that tells the page only once the user stops typing. */
@Component({
  selector: 'app-search-box',
  imports: [ClrFormsModule],
  template: `
    <clr-input-container>
      <label>{{ label() }}</label>
      <input
        #box
        clrInput
        type="search"
        placeholder="Search"
        [value]="text()"
        (input)="text.set(box.value)"
      />
    </clr-input-container>
  `,
})
export class SearchBox {
  readonly label = input.required<string>();

  protected readonly text = signal('');

  /** The trimmed text, 300 ms after the last key. */
  readonly search = outputFromObservable(
    toObservable(this.text).pipe(
      skip(1),
      debounceTime(300),
      map((text) => text.trim()),
      distinctUntilChanged(),
    ),
  );
}
