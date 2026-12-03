import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, DestroyRef, effect, inject, input } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../../../core/http/api-error.model';
import { NotificationService } from '../../../../core/notifications/notification.service';
import {
  ConfirmDialog,
  ConfirmDialogData,
} from '../../../../shared/components/confirm-dialog/confirm-dialog';
import { StockBadge } from '../../../../shared/components/stock-badge/stock-badge';
import {
  ProductFormDialog,
  ProductFormDialogData,
} from '../../components/product-form-dialog/product-form-dialog';
import {
  StockAdjustDialog,
  StockAdjustDialogData,
} from '../../components/stock-adjust-dialog/stock-adjust-dialog';
import { ProductsStore } from '../../data-access/products-store';
import { PRODUCT_CONSTRAINTS, ProductResponse } from '../../models/product.models';

@Component({
  imports: [
    CurrencyPipe,
    DatePipe,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatIconModule,
    MatProgressBarModule,
    StockBadge,
  ],
  selector: 'app-product-detail',
  styleUrl: './product-detail.scss',
  templateUrl: './product-detail.html',
})
export class ProductDetail {
  readonly id = input.required<string>();

  protected readonly store = inject(ProductsStore);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly lowStockThreshold = PRODUCT_CONSTRAINTS.LOW_STOCK_THRESHOLD;

  protected readonly parsedId = computed<number | null>(() => {
    const raw = Number(this.id());
    return Number.isInteger(raw) && raw > 0 ? raw : null;
  });

  constructor() {
    effect(() => {
      const productId = this.parsedId();
      if (productId !== null) {
        void this.store.loadProductById(productId);
        void this.loadCategoriesSafe();
      } else {
        this.store.clearSelectedProduct();
      }
    });

    this.destroyRef.onDestroy(() => {
      this.store.clearSelectedProduct();
    });
  }

  protected onRetry(): void {
    const productId = this.parsedId();
    if (productId !== null) {
      void this.store.loadProductById(productId);
    }
  }

  protected async onQuickAdd(product: ProductResponse, quantity: number): Promise<void> {
    try {
      await this.store.addStock(product.id, quantity);
    } catch (err: unknown) {
      this.showError(err, 'Failed to add stock.');
    }
  }

  protected async onQuickDecrement(product: ProductResponse, quantity: number): Promise<void> {
    try {
      await this.store.decrementStock(product.id, quantity);
    } catch (err: unknown) {
      this.showError(err, 'Failed to decrement stock.');
    }
  }

  protected onAdjustStock(product: ProductResponse): void {
    this.dialog.open<StockAdjustDialog, StockAdjustDialogData, ProductResponse | undefined>(
      StockAdjustDialog,
      {
        width: '440px',
        data: { product },
      },
    );
  }

  protected async onEdit(product: ProductResponse): Promise<void> {
    const categories = await this.loadCategoriesSafe();
    this.dialog.open<ProductFormDialog, ProductFormDialogData, ProductResponse | undefined>(
      ProductFormDialog,
      {
        width: '560px',
        data: {
          mode: 'edit',
          product,
          categories,
        },
      },
    );
  }

  protected async onDelete(product: ProductResponse): Promise<void> {
    const dialogRef = this.dialog.open<ConfirmDialog, ConfirmDialogData, boolean>(ConfirmDialog, {
      width: '420px',
      data: {
        title: 'Delete Product',
        message: `Are you sure you want to delete "${product.name}" (#${product.id})? This action cannot be undone.`,
        confirmLabel: 'Delete',
        isDestructive: true,
      },
    });

    const confirmed = await firstValueFrom(dialogRef.afterClosed());
    if (!confirmed) {
      return;
    }

    try {
      await this.store.deleteProduct(product.id);
      void this.router.navigate(['/products']);
    } catch (err: unknown) {
      this.showError(err, 'Failed to delete product.');
    }
  }

  private showError(err: unknown, fallback: string): void {
    if (err instanceof ApiError) {
      this.notifications.error(err.detail);
    } else {
      this.notifications.error(fallback);
    }
  }

  private async loadCategoriesSafe() {
    try {
      return await this.store.loadCategories();
    } catch {
      return this.store.categories();
    }
  }
}
