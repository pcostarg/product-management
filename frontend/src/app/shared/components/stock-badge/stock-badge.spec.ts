import { TestBed } from '@angular/core/testing';
import { StockBadge } from './stock-badge';

describe('StockBadge', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [StockBadge],
    }).compileComponents();
  });

  it('renders out-of-stock state when quantity is 0', async () => {
    const fixture = TestBed.createComponent(StockBadge);
    fixture.componentRef.setInput('quantity', 0);
    await fixture.whenStable();

    const badge = (fixture.nativeElement as HTMLElement).querySelector('.stock-badge');
    expect(badge?.classList.contains('stock-badge--out-of-stock')).toBe(true);
    expect(badge?.textContent).toContain('0');
    expect(badge?.textContent).toContain('Out of stock');
  });

  it('renders low-stock state when quantity is within default threshold', async () => {
    const fixture = TestBed.createComponent(StockBadge);
    fixture.componentRef.setInput('quantity', 5);
    await fixture.whenStable();

    const badge = (fixture.nativeElement as HTMLElement).querySelector('.stock-badge');
    expect(badge?.classList.contains('stock-badge--low-stock')).toBe(true);
    expect(badge?.textContent).toContain('5');
    expect(badge?.textContent).toContain('Low stock');
  });

  it('renders in-stock state when quantity exceeds threshold', async () => {
    const fixture = TestBed.createComponent(StockBadge);
    fixture.componentRef.setInput('quantity', 25);
    await fixture.whenStable();

    const badge = (fixture.nativeElement as HTMLElement).querySelector('.stock-badge');
    expect(badge?.classList.contains('stock-badge--in-stock')).toBe(true);
    expect(badge?.textContent).toContain('25');
    expect(badge?.textContent).toContain('In stock');
  });

  it('respects a custom lowStockThreshold input', async () => {
    const fixture = TestBed.createComponent(StockBadge);
    fixture.componentRef.setInput('quantity', 15);
    fixture.componentRef.setInput('lowStockThreshold', 20);
    await fixture.whenStable();

    const badge = (fixture.nativeElement as HTMLElement).querySelector('.stock-badge');
    expect(badge?.classList.contains('stock-badge--low-stock')).toBe(true);
    expect(badge?.textContent).toContain('Low stock');
  });
});
