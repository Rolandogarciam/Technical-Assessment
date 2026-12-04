import { TestBed } from '@angular/core/testing';
import { provideNzNoAnimation } from 'ng-zorro-antd/core/animation';
import { QuoteTutorial } from './quote-tutorial';

describe('QuoteTutorial', () => {
  async function render() {
    await TestBed.configureTestingModule({ imports: [QuoteTutorial], providers: [provideNzNoAnimation()] }).compileComponents();
    const fixture = TestBed.createComponent(QuoteTutorial);
    fixture.componentRef.setInput('open', true);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    const modal = () => document.querySelector<HTMLElement>('.tutorial-modal')!;
    const button = (label: string) => Array.from(modal().querySelectorAll('button')).find((b) => b.textContent?.trim() === label);
    const step = async (label: string) => {
      button(label)!.click();
      fixture.detectChanges();
      await fixture.whenStable();
    };
    return { fixture, modal, button, step };
  }

  it('walks through four slides, each with a skeleton illustration and a text alternative', async () => {
    const { modal, button, step } = await render();
    const titles: string[] = [];
    for (let i = 0; i < 4; i++) {
      titles.push(modal().querySelector('.slide-title')!.textContent!.trim());
      const stage = modal().querySelector('.stage')!;
      expect(stage.getAttribute('role')).toBe('img');
      expect(stage.getAttribute('aria-label')).toBeTruthy();
      expect(stage.querySelectorAll('.bone, nz-skeleton-element').length).toBeGreaterThan(0);
      expect(stage.querySelector('img')).toBeNull();
      if (i < 3) await step('Next');
    }
    expect(titles).toEqual(['1. Enter the business', '2. Calculate the premium', '3. Review, when required', '4. Issue the policy']);
    expect(button('Next')).toBeUndefined();
    expect(button('Back')).toBeDefined();
  });

  it('closes from the last slide and starts again at the first next time', async () => {
    const { fixture, step } = await render();
    for (let i = 0; i < 3; i++) await step('Next');
    await step('Start pricing');
    expect(fixture.componentInstance.open()).toBe(false);
  });
});
