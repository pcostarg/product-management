import { computed, inject, Service, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, EMPTY, firstValueFrom, Observable, Subject, switchMap } from 'rxjs';
import { ApiError } from '../../../core/http/api-error.model';
import { PagedResponse } from '../../../core/http/paged-response.model';
import { NotificationService } from '../../../core/notifications/notification.service';
import { CategoryResponse } from '../models/category.models';
import {
  CreateProductRequest,
  PRODUCT_CONSTRAINTS,
  ProductFilter,
  ProductResponse,
  UpdateProductRequest,
} from '../models/product.models';
import { ProductApi } from './product-api';

@Service()
export class ProductsStore {
  private readonly api = inject(ProductApi);
  private readonly notifications = inject(NotificationService);
  private readonly reload$ = new Subject<void>();

  private readonly _products = signal<readonly ProductResponse[]>([]);
  private readonly _page = signal<number>(1);
  private readonly _pageSize = signal<number>(PRODUCT_CONSTRAINTS.DEFAULT_PAGE_SIZE);
  private readonly _totalCount = signal<number>(0);
  private readonly _totalPages = signal<number>(0);
  private readonly _hasNextPage = signal<boolean>(false);
  private readonly _hasPreviousPage = signal<boolean>(false);
  private readonly _filter = signal<ProductFilter>({ mode: 'all' });
  private readonly _selectedProduct = signal<ProductResponse | null>(null);
  private readonly _categories = signal<readonly CategoryResponse[]>([]);
  private readonly _categoriesLoaded = signal<boolean>(false);
  private readonly _loading = signal<boolean>(false);
  private readonly _detailLoading = signal<boolean>(false);
  private readonly _mutating = signal<boolean>(false);
  private readonly _error = signal<ApiError | null>(null);
  private readonly _detailError = signal<ApiError | null>(null);

  readonly products = this._products.asReadonly();
  readonly page = this._page.asReadonly();
  readonly pageSize = this._pageSize.asReadonly();
  readonly totalCount = this._totalCount.asReadonly();
  readonly totalPages = this._totalPages.asReadonly();
  readonly hasNextPage = this._hasNextPage.asReadonly();
  readonly hasPreviousPage = this._hasPreviousPage.asReadonly();
  readonly filter = this._filter.asReadonly();
  readonly selectedProduct = this._selectedProduct.asReadonly();
  readonly categories = this._categories.asReadonly();
  readonly categoriesLoaded = this._categoriesLoaded.asReadonly();
  readonly loading = this._loading.asReadonly();
  readonly detailLoading = this._detailLoading.asReadonly();
  readonly mutating = this._mutating.asReadonly();
  readonly error = this._error.asReadonly();
  readonly detailError = this._detailError.asReadonly();

  readonly isFiltered = computed(() => this._filter().mode !== 'all');
  readonly isEmpty = computed(() => !this._loading() && this._products().length === 0);
  readonly totalStockOnPage = computed(() =>
    this._products().reduce((sum, product) => sum + product.stockQuantity, 0),
  );
  readonly lowStockCountOnPage = computed(
    () =>
      this._products().filter(
        (product) =>
          product.stockQuantity > 0 &&
          product.stockQuantity <= PRODUCT_CONSTRAINTS.LOW_STOCK_THRESHOLD,
      ).length,
  );
  readonly outOfStockCountOnPage = computed(
    () => this._products().filter((product) => product.stockQuantity === 0).length,
  );

  constructor() {
    this.reload$
      .pipe(
        switchMap(() => {
          this._loading.set(true);
          this._error.set(null);

          return this.fetchCurrentPage().pipe(
            catchError((err: unknown) => {
              this._error.set(this.toApiError(err));
              this._loading.set(false);
              return EMPTY;
            }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((response) => {
        this.applyPagedResponse(response);
        this._loading.set(false);
      });
  }

  loadProducts(): void {
    this.reload$.next();
  }

  setPage(page: number, pageSize?: number): void {
    this._page.set(page);
    if (pageSize !== undefined) {
      this._pageSize.set(pageSize);
    }
    this.reload$.next();
  }

  searchByName(name: string): void {
    const trimmed = name.trim();
    this._filter.set(trimmed.length > 0 ? { mode: 'search', name: trimmed } : { mode: 'all' });
    this._page.set(1);
    this.reload$.next();
  }

  filterByStockLevel(min: number | null, max: number | null): void {
    if (min === null && max === null) {
      this._filter.set({ mode: 'all' });
    } else {
      this._filter.set({ mode: 'stock-level', min, max });
    }
    this._page.set(1);
    this.reload$.next();
  }

  clearFilters(): void {
    this._filter.set({ mode: 'all' });
    this._page.set(1);
    this.reload$.next();
  }

  async loadProductById(id: number): Promise<ProductResponse | null> {
    this._detailLoading.set(true);
    this._detailError.set(null);

    try {
      const product = await firstValueFrom(this.api.getProductById(id));
      this._selectedProduct.set(product);
      this.patchProductInList(product);
      return product;
    } catch (err: unknown) {
      this._detailError.set(this.toApiError(err));
      this._selectedProduct.set(null);
      return null;
    } finally {
      this._detailLoading.set(false);
    }
  }

  clearSelectedProduct(): void {
    this._selectedProduct.set(null);
    this._detailError.set(null);
  }

  async loadCategories(force = false): Promise<readonly CategoryResponse[]> {
    if (!force && this._categoriesLoaded()) {
      return this._categories();
    }

    const categories = await firstValueFrom(this.api.getCategories());
    this._categories.set(categories);
    this._categoriesLoaded.set(true);
    return categories;
  }

  async createProduct(request: CreateProductRequest): Promise<ProductResponse> {
    this._mutating.set(true);
    try {
      const created = await firstValueFrom(this.api.createProduct(request));
      this.notifications.success(`Product #${created.id} created.`);
      this.loadProducts();
      return created;
    } finally {
      this._mutating.set(false);
    }
  }

  async updateProduct(id: number, request: UpdateProductRequest): Promise<ProductResponse> {
    this._mutating.set(true);
    try {
      const updated = await firstValueFrom(this.api.updateProduct(id, request));
      this.syncUpdatedProduct(updated);
      this.notifications.success('Product updated.');
      return updated;
    } finally {
      this._mutating.set(false);
    }
  }

  async deleteProduct(id: number): Promise<void> {
    this._mutating.set(true);
    try {
      await firstValueFrom(this.api.deleteProduct(id));

      if (this._selectedProduct()?.id === id) {
        this._selectedProduct.set(null);
      }

      const items = this._products();
      if (items.length === 1 && items[0].id === id && this._page() > 1) {
        this._page.update((current) => current - 1);
      }

      this.notifications.success('Product deleted.');
      this.loadProducts();
    } finally {
      this._mutating.set(false);
    }
  }

  async addStock(id: number, quantity: number): Promise<ProductResponse> {
    this._mutating.set(true);
    try {
      const updated = await firstValueFrom(this.api.addStock(id, quantity));
      this.syncUpdatedProduct(updated);
      this.notifications.success(`Added ${quantity} units to stock.`);
      return updated;
    } finally {
      this._mutating.set(false);
    }
  }

  async decrementStock(id: number, quantity: number): Promise<ProductResponse> {
    this._mutating.set(true);
    try {
      const updated = await firstValueFrom(this.api.decrementStock(id, quantity));
      this.syncUpdatedProduct(updated);
      this.notifications.success(`Removed ${quantity} units from stock.`);
      return updated;
    } finally {
      this._mutating.set(false);
    }
  }

  private fetchCurrentPage(): Observable<PagedResponse<ProductResponse>> {
    const activeFilter = this._filter();
    const page = this._page();
    const pageSize = this._pageSize();

    switch (activeFilter.mode) {
      case 'all':
        return this.api.getProducts(page, pageSize);
      case 'search':
        return this.api.searchProducts(activeFilter.name, page, pageSize);
      case 'stock-level':
        return this.api.getByStockLevel(activeFilter.min, activeFilter.max, page, pageSize);
    }
  }

  private applyPagedResponse(response: PagedResponse<ProductResponse>): void {
    this._products.set(response.items);
    this._page.set(response.page);
    this._pageSize.set(response.pageSize);
    this._totalCount.set(response.totalCount);
    this._totalPages.set(response.totalPages);
    this._hasNextPage.set(response.hasNextPage);
    this._hasPreviousPage.set(response.hasPreviousPage);
  }

  private syncUpdatedProduct(updated: ProductResponse): void {
    this.patchProductInList(updated);
    if (this._selectedProduct()?.id === updated.id) {
      this._selectedProduct.set(updated);
    }
  }

  private patchProductInList(updated: ProductResponse): void {
    this._products.update((items) =>
      items.map((item) => (item.id === updated.id ? updated : item)),
    );
  }

  private toApiError(err: unknown): ApiError {
    if (err instanceof ApiError) {
      return err;
    }
    return new ApiError({
      status: 500,
      title: 'Unexpected Error',
      detail: err instanceof Error ? err.message : 'An unexpected error occurred.',
    });
  }
}
