import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, throwError } from 'rxjs';
import { FormErrorService } from '../services/form-error.service';

/**
 * Global HTTP error interceptor.
 *
 * Responsibilities:
 *  1. Extract the user-facing message from the standardized error envelope.
 *  2. For 400/422 responses, publish per-field errors to FormErrorService
 *     so forms can apply them without custom per-component handling.
 *  3. Navigate to /auth/login on 401 and /unauthorized on 403.
 *  4. Show a toast notification for every other error.
 *  5. Re-throw the error so individual components can apply additional logic.
 *
 * NOTE: The authInterceptor runs BEFORE this one and already attempts a silent
 * token refresh on 401. This interceptor only receives a 401 when refresh
 * also fails (session truly expired).
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const router       = inject(Router);
  const snackBar     = inject(MatSnackBar);
  const formErrorSvc = inject(FormErrorService);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      const body   = error.error as Record<string, unknown> | null;
      const detail = extractDetail(body);

      // ── Publish field-level validation errors ─────────────────────────
      if ((error.status === 400 || error.status === 422) && body) {
        const fieldErrors = extractFieldErrors(body);
        if (fieldErrors.size > 0) {
          formErrorSvc.publish(fieldErrors);
        }
      } else {
        formErrorSvc.clear();
      }

      // ── Route / toast based on HTTP status ────────────────────────────
      switch (error.status) {

        case 0:
          toast(snackBar,
            'Unable to connect to the server. Please check your internet connection.',
            'error'
          );
          break;

        case 400:
          toast(snackBar, detail ?? 'Invalid request. Please check your input.', 'warning');
          break;

        case 401:
          // authInterceptor already attempted a silent refresh; redirect to login.
          router.navigate(['/auth/login']);
          break;

        case 403:
          toast(snackBar, 'You do not have permission to perform this action.', 'warning');
          router.navigate(['/unauthorized']);
          break;

        case 404:
          toast(snackBar, detail ?? 'The requested resource was not found.', 'warning');
          break;

        case 409:
          toast(snackBar, detail ?? 'A conflict occurred. The record may already exist.', 'warning');
          break;

        case 422:
          toast(snackBar,
            detail ?? 'The operation could not be completed. Please review the highlighted fields.',
            'warning'
          );
          break;

        case 423:
          toast(snackBar,
            detail ?? 'Your account is temporarily locked. Please try again later.',
            'error'
          );
          break;

        case 429:
          toast(snackBar, detail ?? 'Too many requests. Please wait a moment and try again.', 'warning');
          break;

        case 503:
          toast(snackBar, 'Service temporarily unavailable. Please try again shortly.', 'error');
          break;

        default:
          if (error.status >= 500) {
            toast(snackBar, 'An unexpected server error occurred. Please try again.', 'error');
          }
          break;
      }

      return throwError(() => error);
    })
  );
};

// ── Helpers ───────────────────────────────────────────────────────────────

function toast(
  snackBar: MatSnackBar,
  message: string,
  type: 'error' | 'warning' | 'info' | 'success'
): void {
  snackBar.open(message, 'Dismiss', {
    duration:           type === 'error' ? 6000 : 4500,
    horizontalPosition: 'end',
    verticalPosition:   'top',
    panelClass:         [`toast-${type}`],
  });
}

function extractDetail(body: Record<string, unknown> | null): string | undefined {
  if (!body) return undefined;

  // errorDetails array — prefer non-field-scoped messages for the toast
  const errorDetails = body['errorDetails'];
  if (Array.isArray(errorDetails) && errorDetails.length > 0) {
    const msgs = (errorDetails as Array<{ message?: string; field?: string }>)
      .filter(e => !e.field)
      .map(e => e.message)
      .filter(Boolean) as string[];
    if (msgs.length > 0) return msgs.join(' · ');

    // All errors are field-scoped — fallback to first message
    const all = (errorDetails as Array<{ message?: string }>)
      .map(e => e.message)
      .filter(Boolean) as string[];
    if (all.length > 0) return all[0];
  }

  // Flat errors dict (FluentValidation shape)
  if (body['errors'] && typeof body['errors'] === 'object' && !Array.isArray(body['errors'])) {
    const errObj = body['errors'] as Record<string, unknown>;
    const msgs: string[] = [];
    for (const val of Object.values(errObj)) {
      if (Array.isArray(val))       msgs.push(...val.map(String));
      else if (typeof val === 'string') msgs.push(val);
    }
    if (msgs.length > 0) return msgs.join(' · ');
  }

  return (
    (body['detail']  as string | undefined) ??
    (body['message'] as string | undefined) ??
    (body['Message'] as string | undefined) ??
    (body['title']   as string | undefined)
  );
}

/**
 * Builds a field→message map from the backend error envelope.
 * Covers both the `errors` dict (FluentValidation shape) and
 * the `errorDetails` array (ApiError shape).
 */
function extractFieldErrors(body: Record<string, unknown>): Map<string, string> {
  const map = new Map<string, string>();

  const errorDetails = body['errorDetails'];
  if (Array.isArray(errorDetails)) {
    for (const e of errorDetails as Array<{ code?: string; message?: string; field?: string }>) {
      if (e.field && e.message) {
        map.set(camelCase(e.field), e.message);
      }
    }
  }

  if (body['errors'] && typeof body['errors'] === 'object' && !Array.isArray(body['errors'])) {
    const errObj = body['errors'] as Record<string, unknown>;
    for (const [field, val] of Object.entries(errObj)) {
      const key = camelCase(field);
      if (!map.has(key)) {
        const msg = Array.isArray(val) ? String(val[0]) : String(val);
        map.set(key, msg);
      }
    }
  }

  return map;
}

/** PascalCase / dot-separated → camelCase for Angular reactive form control names. */
function camelCase(field: string): string {
  // Handle dot-notation: "User.Email" → "email"
  const parts = field.split('.');
  const last  = parts[parts.length - 1];
  return last.charAt(0).toLowerCase() + last.slice(1);
}
