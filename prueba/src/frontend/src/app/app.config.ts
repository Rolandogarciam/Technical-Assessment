import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';

import { routes } from './app.routes';
import { agentInterceptor } from './core/agent/agent.interceptor';
import { apiErrorInterceptor } from './core/api/api-error.interceptor';
import { provideUi } from './ui.config';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    ...provideUi(),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(withInterceptors([agentInterceptor, apiErrorInterceptor])),
  ],
};
