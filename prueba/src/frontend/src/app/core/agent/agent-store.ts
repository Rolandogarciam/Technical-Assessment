import { Injectable, computed, signal } from '@angular/core';

const STORAGE_KEY = 'northgate.agent';

/**
 * Demo users for the "Acting as" switcher. Roles and authentication are out of scope (spec A13), so the
 * role is only part of the display name: it ends up in the audit trail (createdBy, reviewedBy, performedBy)
 * and makes the four-eyes review easy to try by switching user. The API does not check roles.
 */
export const DEMO_AGENTS: readonly string[] = [
  'Maria Lopez (Agent)',
  'Carlos Ruiz (Agent)',
  'Ana Garcia (Underwriter)',
  'Laura Martin (Supervisor)',
];

function read(): string {
  try {
    return localStorage.getItem(STORAGE_KEY) ?? DEMO_AGENTS[0];
  } catch {
    return DEMO_AGENTS[0];
  }
}

/** The agent the user acts as; sent as X-Agent-Id on every request (no authentication in scope). */
@Injectable({ providedIn: 'root' })
export class AgentStore {
  private readonly value = signal(read());

  readonly agents = DEMO_AGENTS;
  readonly agent = this.value.asReadonly();
  readonly hasAgent = computed(() => this.value().trim().length >= 2);

  set(agent: string | null): void {
    const trimmed = (agent ?? '').trim();
    this.value.set(trimmed);
    try {
      localStorage.setItem(STORAGE_KEY, trimmed);
    } catch {
      // Storage may be blocked; the value still applies for this session.
    }
  }
}
