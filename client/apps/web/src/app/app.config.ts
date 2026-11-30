import { ApplicationConfig, provideZoneChangeDetection, APP_INITIALIZER, isDevMode } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { provideHttpClient, withInterceptors, withXsrfConfiguration } from '@angular/common/http';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { provideNativeDateAdapter } from '@angular/material/core';
import { provideServiceWorker } from '@angular/service-worker';
import { provideStore, Store } from '@ngrx/store';
import { provideEffects } from '@ngrx/effects';
import { provideStoreDevtools } from '@ngrx/store-devtools';
import { provideTranslateService } from '@ngx-translate/core';
import { provideTranslateHttpLoader } from '@ngx-translate/http-loader';
import { firstValueFrom, of, catchError, switchMap, map } from 'rxjs';

import { routes } from './app.routes';
import {
  authInterceptor,
  tenantInterceptor,
  errorInterceptor,
  loadingInterceptor,
  CORE_CONFIG,
  authReducer,
  uiReducer,
  AuthActions,
  authEffects,
  AuthService,
} from '@ethelpms/shared/core';
import { environment } from '../environments/environment';

export const appConfig: ApplicationConfig = {
  providers: [
    provideZoneChangeDetection({ eventCoalescing: true }),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(
      withInterceptors([loadingInterceptor, authInterceptor, tenantInterceptor, errorInterceptor]),
      withXsrfConfiguration({ cookieName: 'XSRF-TOKEN', headerName: 'X-XSRF-TOKEN' })
    ),
    provideAnimationsAsync(),
    provideNativeDateAdapter(),
    { provide: CORE_CONFIG, useValue: { apiBaseUrl: environment.apiBaseUrl } },
    provideStore({ auth: authReducer, ui: uiReducer }),
    provideEffects(authEffects),
    provideStoreDevtools({ maxAge: 25, logOnly: environment.production }),
    provideTranslateService({
      lang: environment.defaultLanguage,
      loader: provideTranslateHttpLoader({ prefix: './assets/i18n/', suffix: '.json' })
    }),
    provideServiceWorker('ngsw-worker.js', {
      enabled: !isDevMode(),
      registrationStrategy: 'registerWhenStable:30000'
    }),
    {
      provide: APP_INITIALIZER,
      // Attempt a silent token refresh on every hard-reload.
      // If the user has a valid HttpOnly session cookie the backend re-issues
      // an access token, we fetch their profile, and the session is restored
      // transparently. If the cookie is absent/expired the backend returns 401,
      // we catch it, dispatch restoreSessionFailure, and the authGuard redirects
      // to /auth/login. This eliminates the "logged out on every F5" problem.
      useFactory: (store: Store, authService: AuthService) => () => {
        const tryFromMemory = authService.getAccessToken();
        if (tryFromMemory && !authService.isTokenExpired(tryFromMemory)) {
          // Token still live in this JS process (e.g. a soft navigation that
          // triggered re-evaluation of APP_INITIALIZER — extremely rare but safe).
          return firstValueFrom(
            authService.getProfile().pipe(
              map((user) => store.dispatch(AuthActions.restoreSessionSuccess({ user }))),
              catchError(() => { store.dispatch(AuthActions.restoreSessionFailure()); return of(undefined); })
            )
          );
        }
        // Hard refresh path: attempt silent refresh via HttpOnly cookie.
        return firstValueFrom(
          authService.refreshToken().pipe(
            switchMap(() => authService.getProfile()),
            map((user) => store.dispatch(AuthActions.restoreSessionSuccess({ user }))),
            catchError(() => { store.dispatch(AuthActions.restoreSessionFailure()); return of(undefined); })
          )
        );
      },
      deps: [Store, AuthService],
      multi: true
    }
  ]
};
