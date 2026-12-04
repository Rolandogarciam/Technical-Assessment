import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzIconModule } from 'ng-zorro-antd/icon';
import { NzLayoutModule } from 'ng-zorro-antd/layout';
import { NzMenuModule } from 'ng-zorro-antd/menu';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { filter, map } from 'rxjs';
import { AgentStore } from './core/agent/agent-store';

type Section = 'policies' | 'quotes' | 'review' | 'new-quote';

interface NavItem {
  id: Section;
  label: string;
  icon: string;
  link: string;
  query?: Record<string, string>;
}

const NAV: NavItem[] = [
  { id: 'policies', label: 'Policies', icon: 'file-text', link: '/policies' },
  { id: 'quotes', label: 'Quotes', icon: 'table', link: '/quotes' },
  { id: 'review', label: 'Review Queue', icon: 'audit', link: '/quotes', query: { status: 'PendingReview' } },
  { id: 'new-quote', label: 'Price Quote', icon: 'calculator', link: '/quotes/new' },
];

function sectionOf(url: string): { section: Section; crumb: string } {
  const [path, query = ''] = url.split('?');
  if (path === '/quotes/new') return { section: 'new-quote', crumb: 'Quotes / Price New Quote' };
  if (path === '/quotes') {
    return new URLSearchParams(query).get('status') === 'PendingReview'
      ? { section: 'review', crumb: 'Underwriting / Review Queue' }
      : { section: 'quotes', crumb: 'Quotes / Register' };
  }
  if (path.startsWith('/quotes/')) return { section: 'quotes', crumb: 'Quotes / Quote Detail' };
  if (path.startsWith('/policies/')) return { section: 'policies', crumb: 'Policies / Policy Detail & History' };
  return { section: 'policies', crumb: 'Policies / Register' };
}

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, FormsModule, NzLayoutModule, NzMenuModule, NzIconModule, NzButtonModule, NzSelectModule],
  templateUrl: './app.html',
  styleUrl: './app.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  private readonly router = inject(Router);
  protected readonly agents = inject(AgentStore);

  protected readonly nav = NAV;
  protected readonly collapsed = signal(false);

  private readonly url = toSignal(
    this.router.events.pipe(
      filter((e): e is NavigationEnd => e instanceof NavigationEnd),
      map((e) => e.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );
  protected readonly current = computed(() => sectionOf(this.url()));

  protected setAgent(agent: string | null): void {
    this.agents.set(agent);
  }

  /** On small screens the sidebar overlays the page, so close it after navigating. */
  protected navigated(): void {
    if (typeof window !== 'undefined' && window.matchMedia?.('(max-width: 991px)').matches) this.collapsed.set(true);
  }
}
