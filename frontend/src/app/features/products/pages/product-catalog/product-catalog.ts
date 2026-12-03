import { Component, inject, OnInit } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../../../core/http/api-error.model';
import { NotificationService } from '../../../../core/notifications/notification.service';
import {
  ConfirmDialog,
  ConfirmDialogData,
} from '../../../../shared/components/confirm-dialog/confirm-dialog';
import { ProductFilterBar } from '../../components/product-filter-bar/product-filter-bar';
import { ProductTable } from '../../components/product-table/product-table';
import { ProductsStore } from '../../data-access/products-store';
import { PRODUCT_CONSTRAINTS, ProductResponse } from '../../models/product.models';

@Component({
  imports: [
    MatButtonModule,
    MatCardModule,
    MatIconModule,
    MatPaginatorModule,
    MatProgressBarModule,
    ProductFilterBar,
    ProductTable,
  ],
  selector: 'app-product-catalog',
  styleUrl: './product-catalog.scss',
  templateUrl: './product-catalog.html',
})
export class ProductCatalog implements OnInit {
  protected readonly store = inject(ProductsStore);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(NotificationService);

  protected readonly pageSizeOptions = PRODUCT_CONSTRAINTS.PAGE_SIZE_OPTIONS;

  ngOnInit(): void {
    this.store.loadProducts();
    void this.store.loadCategories();
  }

  protected onPageChange(event: PageEvent): void {
    this.store.setPage(event.pageIndex + 1, event.pageSize);
  }

  protected onCreateProduct(): void {
    this.notifications.info('Create/Edit and Stock Adjustment dialogs will be added in Chunk 4.');
  }

  protected onEditProduct(_product: ProductResponse): void {
    this.notifications.info('Create/Edit and Stock Adjustment dialogs will be added in Chunk 4.');
  }

  protected onAdjustStock(_product: ProductResponse): void {
    this.notifications.info('Create/Edit and Stock Adjustment dialogs will be added in Chunk 4.');
  }

  protected async onDeleteProduct(product: ProductResponse): Promise<void> {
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
    } catch (err: unknown) {
      if (err instanceof ApiError) {
        this.notifications.error(err.detail);
      } else {
        this.notifications.error('Failed to delete product.');
      }
    }
  }
}
