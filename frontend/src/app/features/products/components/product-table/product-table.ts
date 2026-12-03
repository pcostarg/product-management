import { CurrencyPipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { StockBadge } from '../../../../shared/components/stock-badge/stock-badge';
import { PRODUCT_CONSTRAINTS, ProductResponse } from '../../models/product.models';

@Component({
  imports: [
    CurrencyPipe,
    RouterLink,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatTooltipModule,
    StockBadge,
  ],
  selector: 'app-product-table',
  styleUrl: './product-table.scss',
  templateUrl: './product-table.html',
})
export class ProductTable {
  readonly products = input.required<readonly ProductResponse[]>();
  readonly loading = input<boolean>(false);
  readonly mutating = input<boolean>(false);

  readonly edit = output<ProductResponse>();
  readonly delete = output<ProductResponse>();
  readonly adjustStock = output<ProductResponse>();

  protected readonly displayedColumns = [
    'id',
    'name',
    'sku',
    'category',
    'price',
    'stock',
    'actions',
  ] as const;

  protected readonly lowStockThreshold = PRODUCT_CONSTRAINTS.LOW_STOCK_THRESHOLD;
}
