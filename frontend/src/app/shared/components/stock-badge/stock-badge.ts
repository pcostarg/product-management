import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type StockStatus = 'out-of-stock' | 'low-stock' | 'in-stock';

@Component({
  selector: 'app-stock-badge',
  templateUrl: './stock-badge.html',
  styleUrl: './stock-badge.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StockBadge {
  readonly quantity = input.required<number>();
  readonly lowStockThreshold = input<number>(10);

  protected readonly status = computed<StockStatus>(() => {
    const qty = this.quantity();
    if (qty <= 0) {
      return 'out-of-stock';
    }
    if (qty <= this.lowStockThreshold()) {
      return 'low-stock';
    }
    return 'in-stock';
  });

  protected readonly label = computed<string>(() => {
    switch (this.status()) {
      case 'out-of-stock':
        return 'Out of stock';
      case 'low-stock':
        return 'Low stock';
      case 'in-stock':
        return 'In stock';
    }
  });
}
