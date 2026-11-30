import { createReducer, on } from '@ngrx/store';
import { UiActions } from './ui.actions';

export const UI_FEATURE_KEY = 'ui';

export interface UiState {
  sidebarCollapsed: boolean;
  theme: 'light' | 'dark';
  language: string;
  /** Number of in-flight HTTP requests managed by loadingInterceptor */
  pendingRequests: number;
}

export const initialUiState: UiState = {
  sidebarCollapsed: false,
  theme: 'light',
  language: 'en',
  pendingRequests: 0,
};

export const uiReducer = createReducer(
  initialUiState,

  on(UiActions.toggleSidebar, (state) => ({
    ...state,
    sidebarCollapsed: !state.sidebarCollapsed,
  })),

  on(UiActions.setSidebarCollapsed, (state, { collapsed }) => ({
    ...state,
    sidebarCollapsed: collapsed,
  })),

  on(UiActions.setTheme, (state, { theme }) => ({
    ...state,
    theme,
  })),

  on(UiActions.setLanguage, (state, { language }) => ({
    ...state,
    language,
  })),

  on(UiActions.incrementPending, (state) => ({
    ...state,
    pendingRequests: state.pendingRequests + 1,
  })),

  on(UiActions.decrementPending, (state) => ({
    ...state,
    pendingRequests: Math.max(0, state.pendingRequests - 1),
  }))
);
