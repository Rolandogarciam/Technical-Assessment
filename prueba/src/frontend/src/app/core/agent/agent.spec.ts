import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AgentStore, DEMO_AGENTS } from './agent-store';
import { agentInterceptor } from './agent.interceptor';

describe('Agent identity', () => {
  beforeEach(() => {
    localStorage.removeItem('northgate.agent');
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([agentInterceptor])), provideHttpClientTesting()],
    });
  });

  it('sends X-Agent-Id once an agent is set and remembers it', () => {
    TestBed.inject(AgentStore).set('  maria.lopez ');
    TestBed.inject(HttpClient).post('/api/quotes', {}).subscribe();

    const req = TestBed.inject(HttpTestingController).expectOne('/api/quotes');
    expect(req.request.headers.get('X-Agent-Id')).toBe('maria.lopez');
    expect(localStorage.getItem('northgate.agent')).toBe('maria.lopez');
  });

  it('defaults to the first demo user when nothing is stored', () => {
    expect(TestBed.inject(AgentStore).agent()).toBe(DEMO_AGENTS[0]);
    expect(DEMO_AGENTS).toHaveLength(4);
  });

  it('sends no header when no agent is set', () => {
    TestBed.inject(AgentStore).set('');
    expect(TestBed.inject(AgentStore).hasAgent()).toBe(false);
    TestBed.inject(HttpClient).get('/api/quotes').subscribe();

    expect(TestBed.inject(HttpTestingController).expectOne('/api/quotes').request.headers.has('X-Agent-Id')).toBe(false);
  });
});
