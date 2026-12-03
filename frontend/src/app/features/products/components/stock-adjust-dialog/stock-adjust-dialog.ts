import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { ApiError } from '../../../../core/http/api-error.model';
import { ProductsStore } from '../../data-access/products-store';
import { ProductResponse } from '../../models/product.models';

export interface StockAdjustDialogData {
  readonly product: ProductResponse;
  readonly initialAction?: 'add' | 'decrement';
}

@Component({
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonToggleModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
  ],
  selector: 'app-stock-adjust-dialog',
  styleUrl: './stock-adjust-dialog.scss',
  templateUrl: './stock-adjust-dialog.html',
})
export class StockAdjustDialog {
  protected readonly data = inject<StockAdjustDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(
    MatDialogRef<StockAdjustDialog, ProductResponse | undefined>,
  );
  private readonly store = inject(ProductsStore);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly submitting = signal(false);
  protected readonly serverError = signal<string | null>(null);

  protected readonly form = this.fb.group({
    action: this.fb.control<'add' | 'decrement'>(this.data.initialAction ?? 'add'),
    quantity: [1, [Validators.required, Validators.min(1), Validators.pattern(/^\d+$/)]],
  });

  private readonly formValue = toSignal(this.form.valueChanges, {
    initialValue: this.form.getRawValue(),
  });

  protected readonly projectedStock = computed(() => {
    const current = this.formValue();
    const qty = Number(current.quantity ?? 0);
    if (!Number.isFinite(qty) || qty < 0) {
      return this.data.product.stockQuantity;
    }
    return current.action === 'decrement'
      ? this.data.product.stockQuantity - qty
      : this.data.product.stockQuantity + qty;
  });

  protected onCancel(): void {
    this.dialogRef.close();
  }

  protected async onSubmit(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.serverError.set(null);

    const { action, quantity } = this.form.getRawValue();
    const parsedQty = Number(quantity);

    try {
      const updated =
        action === 'add'
          ? await this.store.addStock(this.data.product.id, parsedQty)
          : await this.store.decrementStock(this.data.product.id, parsedQty);

      this.dialogRef.close(updated);
    } catch (err: unknown) {
      if (err instanceof ApiError) {
        this.serverError.set(err.detail);
      } else {
        this.serverError.set('Failed to update stock level.');
      }
    } finally {
      this.submitting.set(false);
    }
  }
}
