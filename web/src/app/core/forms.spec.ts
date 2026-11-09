import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { form, required, schema, submit } from '@angular/forms/signals';
import { Observable, of, throwError } from 'rxjs';
import { fieldError, formError, sendToApi } from './forms';

interface Draft {
  title: string;
}

const draftSchema = schema<Draft>((d) => required(d.title, { message: 'Give it a title.' }));

/** A form wired to `call`; returns the form, its model and what `done` received. */
function setUp(call: (value: Draft) => Observable<string>) {
  const done: string[] = [];
  const model = signal<Draft>({ title: '' });
  const f = TestBed.runInInjectionContext(() =>
    form(model, draftSchema, { submission: sendToApi(call, (result) => done.push(result)) }),
  );
  return { f, model, done };
}

describe('sendToApi', () => {
  it('does not call the API while a rule fails, and shows the rule message', async () => {
    const call = vi.fn(() => of('saved'));
    const { f, done } = setUp(call);

    expect(await submit(f)).toBe(false);

    expect(call).not.toHaveBeenCalled();
    expect(done).toEqual([]);
    expect(f.title().touched()).toBe(true);
    expect(fieldError(f.title)).toBe('Give it a title.');
  });

  it('sends the value and hands the answer to done', async () => {
    const call = vi.fn((value: Draft) => of(`saved ${value.title}`));
    const { f, model, done } = setUp(call);
    model.set({ title: 'Leak' });

    expect(await submit(f)).toBe(true);

    expect(call).toHaveBeenCalledWith({ title: 'Leak' });
    expect(done).toEqual(['saved Leak']);
  });

  it('shows the API validation errors on the fields and other failures on the form', async () => {
    const { f, model } = setUp(() =>
      throwError(
        () => new HttpErrorResponse({ status: 400, error: { errors: { Title: ['Taken.'] } } }),
      ),
    );
    model.set({ title: 'Leak' });

    expect(await submit(f)).toBe(false);
    expect(fieldError(f.title)).toBe('Taken.');
    expect(formError(f)).toBeNull();

    const other = setUp(() => throwError(() => new HttpErrorResponse({ status: 0 })));
    other.model.set({ title: 'Leak' });
    await submit(other.f);
    expect(formError(other.f)).toBe('The server cannot be reached.');
  });
});
