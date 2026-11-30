import { createActionGroup, emptyProps, props } from '@ngrx/store';

export const UiActions = createActionGroup({
  source: 'UI',
  events: {
    'Toggle Sidebar': emptyProps(),
    'Set Sidebar Collapsed': props<{ collapsed: boolean }>(),
    'Set Theme': props<{ theme: 'light' | 'dark' }>(),
    'Set Language': props<{ language: string }>(),
    /** Increment the in-flight HTTP request counter (dispatched by loadingInterceptor) */
    'Increment Pending': emptyProps(),
    /** Decrement the in-flight HTTP request counter (dispatched by loadingInterceptor) */
    'Decrement Pending': emptyProps(),
  },
});
