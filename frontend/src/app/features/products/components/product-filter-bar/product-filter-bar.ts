import { Component, effect, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { debounceTime } from 'rxjs';
import { ProductFilter } from '../../models/product.models';

export interface StockRangeSelection {
  readonly min: number | null;
  readonly max: number | null;
}

@Component({
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
  ],
  selector: 'app-product-filter-bar',
  styleUrl: './product-filter-bar.scss',
  templateUrl: './product-filter-bar.html',
})
export class ProductFilterBar {
  readonly activeFilter = input.required<ProductFilter>();
  readonly loading = input<boolean>(false);

  readonly searchChange = output<string>();
  readonly stockRangeApply = output<StockRangeSelection>();
  readonly clear = output<void>();

  protected readonly searchControl = new FormControl<string>('', { nonNullable: true });
  protected readonly stockRangeForm = new FormGroup({
    min: new FormControl<number | null>(null),
    max: new FormControl<number | null>(null),
  });
  protected readonly rangeError = signal<string | null>(null);

  private lastEmittedSearch = '';

  constructor() {
    this.searchControl.valueChanges
      .pipe(debounceTime(300), takeUntilDestroyed())
      .subscribe((value) => {
        if (value === this.lastEmittedSearch) {
          return;
        }
        this.lastEmittedSearch = value;
        this.rangeError.set(null);
        this.stockRangeForm.reset({ min: null, max: null }, { emitEvent: false });
        this.searchChange.emit(value);
      });

    effect(() => {
      if (this.activeFilter().mode === 'all') {
        this.rangeError.set(null);
        if (this.searchControl.value.trim().length > 0) {
          this.lastEmittedSearch = '';
          this.searchControl.setValue('', { emitEvent: false });
        }
        this.stockRangeForm.reset({ min: null, max: null }, { emitEvent: false });
      }
    });
  }

  protected clearSearch(): void {
    this.lastEmittedSearch = '';
    this.searchControl.setValue('', { emitEvent: false });
    this.searchChange.emit('');
  }

  protected onApplyStockRange(): void {
    const raw = this.stockRangeForm.getRawValue();
    const min = this.normalizeBound(raw.min);
    const max = this.normalizeBound(raw.max);

    if ((min !== null && min < 0) || (max !== null && max < 0)) {
      this.rangeError.set('Stock bounds cannot be negative.');
      return;
    }

    if ((min !== null && !Number.isInteger(min)) || (max !== null && !Number.isInteger(max))) {
      this.rangeError.set('Stock bounds must be whole numbers.');
      return;
    }

    if (min !== null && max !== null && min > max) {
      this.rangeError.set('Min stock cannot exceed max stock.');
      return;
    }

    this.rangeError.set(null);
    this.lastEmittedSearch = '';
    this.searchControl.setValue('', { emitEvent: false });
    this.stockRangeApply.emit({ min, max });
  }

  protected onClear(): void {
    this.rangeError.set(null);
    this.lastEmittedSearch = '';
    this.searchControl.setValue('', { emitEvent: false });
    this.stockRangeForm.reset({ min: null, max: null }, { emitEvent: false });
    this.clear.emit();
  }

  private normalizeBound(value: number | string | null): number | null {
    if (value === null || value === '') {
      return null;
    }
    const parsed = Number(value);
    return Number.isNaN(parsed) ? null : parsed;
  }
}
