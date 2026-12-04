import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { DEMO_AGENTS } from './core/agent/agent-store';

describe('App', () => {
  it('renders the workbench sidebar, navigation and the acting-agent switcher', async () => {
    localStorage.removeItem('northgate.agent');
    await TestBed.configureTestingModule({ imports: [App], providers: [provideRouter([])] }).compileComponents();
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelector('.brand')?.textContent).toContain('Northgate Cover');
    const links = Array.from(el.querySelectorAll('nav a')).map((a) => a.textContent?.trim());
    expect(links).toEqual(['Policies', 'Quotes', 'Review Queue', 'Price Quote']);
    expect(el.querySelector('.new-quote')?.textContent).toContain('New Quote');
    expect(el.querySelector('.agent nz-select')?.textContent).toContain(DEMO_AGENTS[0]);
  });
});
