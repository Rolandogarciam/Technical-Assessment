import { ChangeDetectionStrategy, Component, computed, model, signal } from '@angular/core';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzIconModule } from 'ng-zorro-antd/icon';
import { NzModalModule } from 'ng-zorro-antd/modal';
import { NzSkeletonModule } from 'ng-zorro-antd/skeleton';
import { NzStepsModule } from 'ng-zorro-antd/steps';

interface Slide {
  title: string;
  text: string;
  /** Text alternative for the animated illustration. */
  alt: string;
}

const SLIDES: Slide[] = [
  {
    title: 'Enter the business',
    text: 'Type the business name, pick its type, and enter the insured value and the start date.',
    alt: 'A form with four fields being filled in one after another.',
  },
  {
    title: 'Calculate the premium',
    text: "Northgate's rating service prices the quote and shows how it was calculated, line by line.",
    alt: 'The calculate button is pressed and a quote card appears with the premium and its breakdown.',
  },
  {
    title: 'Review, when required',
    text: 'Large or hazardous risks need a second agent. Switch the acting agent in the sidebar to approve or reject.',
    alt: 'A quote flagged for review; the acting agent changes and the quote is approved.',
  },
  {
    title: 'Issue the policy',
    text: 'Open the quote and issue it. The policy keeps every version and premium movement.',
    alt: 'A quote turns into a policy with its version history.',
  },
];

/**
 * "How it works" popup for the Price Quote page. Each slide has a looping, GIF-like illustration drawn only
 * with skeleton placeholders (no screenshots, so it never goes stale). Motion stops for prefers-reduced-motion.
 */
@Component({
  selector: 'app-quote-tutorial',
  imports: [NzModalModule, NzStepsModule, NzSkeletonModule, NzButtonModule, NzIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './quote-tutorial.html',
  styleUrl: './quote-tutorial.css',
})
export class QuoteTutorial {
  readonly open = model(false);

  protected readonly slides = SLIDES;
  protected readonly index = signal(0);
  protected readonly slide = computed(() => SLIDES[this.index()]);
  protected readonly isLast = computed(() => this.index() === SLIDES.length - 1);

  protected go(index: number): void {
    this.index.set(Math.max(0, Math.min(SLIDES.length - 1, index)));
  }

  protected close(): void {
    this.open.set(false);
    this.index.set(0);
  }
}
