import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { form } from '@angular/forms/signals';
import { isNotFound, problemMessage, submissionErrors } from './problem';

const httpError = (status: number, error: unknown = null) =>
  new HttpErrorResponse({ status, error, url: '/api/v1/x' });

describe('problemMessage', () => {
  it('shows the title of a problem details answer', () => {
    expect(problemMessage(httpError(409, { title: 'The request is already Closed.' }))).toBe(
      'The request is already Closed.',
    );
  });

  it('explains an unreachable server and a missing resource', () => {
    expect(problemMessage(httpError(0))).toBe('The server cannot be reached.');
    expect(problemMessage(httpError(404))).toBe('It does not exist or you cannot see it.');
  });

  it('unwraps the HTTP error a resource puts in Error.cause', () => {
    const wrapped = new Error('resource failed', { cause: httpError(404) });
    expect(isNotFound(wrapped)).toBe(true);
    expect(problemMessage(wrapped)).toBe('It does not exist or you cannot see it.');
  });

  it('falls back to a generic message', () => {
    expect(problemMessage(new Error('boom'))).toBe('Something went wrong. Try again.');
  });
});

describe('submissionErrors', () => {
  const draft = () =>
    TestBed.runInInjectionContext(() => form(signal({ title: '', description: '' })));

  it('puts the fields of a 400 validation problem on the matching fields', () => {
    const f = draft();
    const errors = submissionErrors(
      f,
      httpError(400, { errors: { Title: ['Too long.', 'Not allowed.'], Unknown: ['x'] } }),
    );

    expect(errors).toEqual([
      { kind: 'server', message: 'Too long. Not allowed.', fieldTree: f.title },
    ]);
  });

  it('puts anything else on the form itself', () => {
    const f = draft();
    expect(submissionErrors(f, httpError(409, { title: 'Already assigned.' }))).toEqual([
      { kind: 'server', message: 'Already assigned.' },
    ]);
    expect(submissionErrors(f, httpError(400, { errors: { Other: ['x'] } }))).toEqual([
      { kind: 'server', message: 'Something went wrong. Try again.' },
    ]);
  });
});
