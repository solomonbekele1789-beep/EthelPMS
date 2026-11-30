import { Injectable, signal, computed } from '@angular/core';
import { AbstractControl, FormGroup } from '@angular/forms';

/**
 * Stores field-level validation errors returned by the backend (HTTP 400/422)
 * and provides helpers for applying them to Angular reactive forms.
 *
 * Usage in a form component:
 *
 * ```ts
 * private readonly formErrors = inject(FormErrorService);
 *
 * ngOnInit() {
 *   // Apply backend errors to the form whenever they change
 *   effect(() => {
 *     this.formErrors.applyToForm(this.myForm);
 *   });
 * }
 *
 * onSubmit() {
 *   // Clear stale backend errors before each submission
 *   this.formErrors.clear();
 *   this.myService.save(this.myForm.value).subscribe({ error: () => {} });
 * }
 * ```
 *
 * The error interceptor calls `publish()` / `clear()` automatically, so
 * components only need to call `applyToForm()` to surface the field errors.
 */
@Injectable({ providedIn: 'root' })
export class FormErrorService {
  /** Reactive map of field-name → server-side error message. */
  private readonly _errors = signal<Map<string, string>>(new Map());

  /** Read-only view of all current field errors. */
  readonly errors = computed(() => this._errors());

  /** True when there is at least one field error. */
  readonly hasErrors = computed(() => this._errors().size > 0);

  /**
   * Called by the error interceptor when a 400/422 response arrives with
   * field-scoped `errorDetails` or `errors` data.
   */
  publish(errors: Map<string, string>): void {
    this._errors.set(new Map(errors));
  }

  /** Clears all stored errors. Call this before each form submission. */
  clear(): void {
    this._errors.set(new Map());
  }

  /**
   * Returns the error message for a specific field, or `null` if none.
   * Field name matching is case-insensitive.
   */
  getError(field: string): string | null {
    const key = field.charAt(0).toLowerCase() + field.slice(1);
    return this._errors().get(key) ?? null;
  }

  /**
   * Applies server-side errors to an Angular `FormGroup`.
   * Sets `{ serverError: '<message>' }` on each matching control.
   * Controls without server errors have their `serverError` validator error removed.
   *
   * @param form - The reactive form to patch.
   * @param clearFirst - When true (default), clears `serverError` from all
   *                     controls before applying new errors.
   */
  applyToForm(form: FormGroup, clearFirst = true): void {
    if (clearFirst) {
      this.clearFormErrors(form);
    }

    for (const [field, message] of this._errors()) {
      const control = form.get(field);
      if (control) {
        setServerError(control, message);
      }
    }
  }

  /**
   * Removes the `serverError` validator error from every control in the form.
   */
  clearFormErrors(form: FormGroup): void {
    for (const control of Object.values(form.controls)) {
      clearServerError(control);
    }
  }
}

// ── Internal helpers ──────────────────────────────────────────────────────

function setServerError(control: AbstractControl, message: string): void {
  const existing = control.errors ?? {};
  control.setErrors({ ...existing, serverError: message });
  control.markAsTouched();
}

function clearServerError(control: AbstractControl): void {
  if (!control.errors) return;
  const { serverError: _, ...remaining } = control.errors;
  control.setErrors(Object.keys(remaining).length > 0 ? remaining : null);
}
