import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Store } from '@ngrx/store';
import { finalize } from 'rxjs';
import { UiActions } from '../store/ui.actions';

/**
 * Tracks in-flight HTTP requests and updates the global UI loading counter.
 * The main layout subscribes to `selectGlobalLoading` and shows/hides the
 * top-of-page progress bar accordingly.
 *
 * Place this FIRST in the interceptor chain so it wraps every request.
 */
export const loadingInterceptor: HttpInterceptorFn = (req, next) => {
  const store = inject(Store);

  store.dispatch(UiActions.incrementPending());

  return next(req).pipe(
    finalize(() => store.dispatch(UiActions.decrementPending()))
  );
};
