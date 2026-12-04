import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AgentStore } from './agent-store';

export const agentInterceptor: HttpInterceptorFn = (req, next) => {
  const agent = inject(AgentStore).agent().trim();
  return next(agent ? req.clone({ setHeaders: { 'X-Agent-Id': agent } }) : req);
};
