import { MoneyPipe } from './money.pipe';

describe('MoneyPipe', () => {
  const pipe = new MoneyPipe();

  it('formats euros with two decimals and thousands separators', () => {
    expect(pipe.transform(2244)).toBe('€2,244.00');
    expect(pipe.transform(150)).toBe('€150.00');
    expect(pipe.transform(25.925)).toBe('€25.93');
  });

  it('shows negative amounts with a minus sign', () => {
    expect(pipe.transform(-12.5)).toBe('-€12.50');
  });

  it('renders nothing for missing values', () => {
    expect(pipe.transform(null)).toBe('');
    expect(pipe.transform(undefined)).toBe('');
  });
});
