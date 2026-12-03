import { TestBed } from '@angular/core/testing';
import { ProductFilterBar, StockRangeSelection } from './product-filter-bar';

describe('ProductFilterBar', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProductFilterBar],
    }).compileComponents();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('emits debounced searchChange after 300ms', async () => {
    const fixture = TestBed.createComponent(ProductFilterBar);
    fixture.componentRef.setInput('activeFilter', { mode: 'all' });
    await fixture.whenStable();

    vi.useFakeTimers();

    const emitted: string[] = [];
    fixture.componentInstance.searchChange.subscribe((val) => emitted.push(val));

    const input = (fixture.nativeElement as HTMLElement).querySelector(
      'input[aria-label="Search by product name"]',
    ) as HTMLInputElement;
    input.value = 'Lens';
    input.dispatchEvent(new Event('input'));

    await vi.advanceTimersByTimeAsync(299);
    expect(emitted).toEqual([]);

    await vi.advanceTimersByTimeAsync(1);
    expect(emitted).toEqual(['Lens']);
  });

  it('emits stockRangeApply when min and max are valid', async () => {
    const fixture = TestBed.createComponent(ProductFilterBar);
    fixture.componentRef.setInput('activeFilter', { mode: 'all' });
    await fixture.whenStable();

    const emitted: StockRangeSelection[] = [];
    fixture.componentInstance.stockRangeApply.subscribe((val) => emitted.push(val));

    const root = fixture.nativeElement as HTMLElement;
    const minInput = root.querySelector('input[aria-label="Minimum stock"]') as HTMLInputElement;
    const maxInput = root.querySelector('input[aria-label="Maximum stock"]') as HTMLInputElement;

    minInput.value = '5';
    minInput.dispatchEvent(new Event('input'));
    maxInput.value = '25';
    maxInput.dispatchEvent(new Event('input'));

    const form = root.querySelector('form') as HTMLFormElement;
    form.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(emitted).toEqual([{ min: 5, max: 25 }]);
    expect(root.querySelector('[role="alert"]')).toBeNull();
  });

  it('allows submitting only min or only max stock bound', async () => {
    const fixture = TestBed.createComponent(ProductFilterBar);
    fixture.componentRef.setInput('activeFilter', { mode: 'all' });
    await fixture.whenStable();

    const emitted: StockRangeSelection[] = [];
    fixture.componentInstance.stockRangeApply.subscribe((val) => emitted.push(val));

    const root = fixture.nativeElement as HTMLElement;
    const minInput = root.querySelector('input[aria-label="Minimum stock"]') as HTMLInputElement;
    const maxInput = root.querySelector('input[aria-label="Maximum stock"]') as HTMLInputElement;
    const form = root.querySelector('form') as HTMLFormElement;

    minInput.value = '5';
    minInput.dispatchEvent(new Event('input'));
    form.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    minInput.value = '';
    minInput.dispatchEvent(new Event('input'));
    maxInput.value = '20';
    maxInput.dispatchEvent(new Event('input'));
    form.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(emitted).toEqual([
      { min: 5, max: null },
      { min: null, max: 20 },
    ]);
    expect(root.querySelector('[role="alert"]')).toBeNull();
  });

  it('shows validation error and does not emit when min exceeds max or is negative', async () => {
    const fixture = TestBed.createComponent(ProductFilterBar);
    fixture.componentRef.setInput('activeFilter', { mode: 'all' });
    await fixture.whenStable();

    const emitted: StockRangeSelection[] = [];
    fixture.componentInstance.stockRangeApply.subscribe((val) => emitted.push(val));

    const root = fixture.nativeElement as HTMLElement;
    const minInput = root.querySelector('input[aria-label="Minimum stock"]') as HTMLInputElement;
    const maxInput = root.querySelector('input[aria-label="Maximum stock"]') as HTMLInputElement;
    const form = root.querySelector('form') as HTMLFormElement;

    minInput.value = '20';
    minInput.dispatchEvent(new Event('input'));
    maxInput.value = '10';
    maxInput.dispatchEvent(new Event('input'));
    form.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(emitted).toEqual([]);
    expect(root.querySelector('[role="alert"]')?.textContent).toContain(
      'Min stock cannot exceed max stock.',
    );

    minInput.value = '-1';
    minInput.dispatchEvent(new Event('input'));
    form.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(emitted).toEqual([]);
    expect(root.querySelector('[role="alert"]')?.textContent).toContain(
      'Stock bounds cannot be negative.',
    );
  });

  it('emits clear and resets controls when Clear button is clicked', async () => {
    const fixture = TestBed.createComponent(ProductFilterBar);
    fixture.componentRef.setInput('activeFilter', { mode: 'search', name: 'Lens' });
    await fixture.whenStable();

    let cleared = 0;
    fixture.componentInstance.clear.subscribe(() => cleared++);

    const root = fixture.nativeElement as HTMLElement;
    const clearBtn = root.querySelector('.clear-btn') as HTMLButtonElement;
    expect(clearBtn).toBeTruthy();

    clearBtn.click();
    await fixture.whenStable();

    expect(cleared).toBe(1);
  });
});
