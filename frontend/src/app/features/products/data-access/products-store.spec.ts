import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ApiError } from '../../../core/http/api-error.model';
import { PagedResponse } from '../../../core/http/paged-response.model';
import { NotificationService } from '../../../core/notifications/notification.service';
import { CategoryResponse } from '../models/category.models';
import {
  CreateProductRequest,
  ProductResponse,
  UpdateProductRequest,
} from '../models/product.models';
import { ProductApi } from './product-api';
import { ProductsStore } from './products-store';

function makeProduct(overrides: Partial<ProductResponse> = {}): ProductResponse {
  return {
    id: 100001,
    name: 'Optical Frame',
    description: 'Lightweight titanium frame',
    sku: 'FRM-100',
    price: 149.5,
    stockQuantity: 20,
    categoryId: 1,
    categoryName: 'Frames',
    rowVersion: 'v1',
    createdAtUtc: '2026-12-01T10:00:00Z',
    updatedAtUtc: null,
    ...overrides,
  };
}

function makePage(
  items: readonly ProductResponse[],
  page = 1,
  pageSize = 10,
  totalCount = items.length,
): PagedResponse<ProductResponse> {
  const totalPages = totalCount === 0 ? 0 : Math.ceil(totalCount / pageSize);
  return {
    items,
    page,
    pageSize,
    totalCount,
    totalPages,
    hasNextPage: page < totalPages,
    hasPreviousPage: page > 1 && totalPages > 0,
  };
}

describe('ProductsStore', () => {
  let store: ProductsStore;
  let apiMock: {
    getProducts: ReturnType<typeof vi.fn>;
    getProductById: ReturnType<typeof vi.fn>;
    createProduct: ReturnType<typeof vi.fn>;
    updateProduct: ReturnType<typeof vi.fn>;
    deleteProduct: ReturnType<typeof vi.fn>;
    addStock: ReturnType<typeof vi.fn>;
    decrementStock: ReturnType<typeof vi.fn>;
    searchProducts: ReturnType<typeof vi.fn>;
    getByStockLevel: ReturnType<typeof vi.fn>;
    getCategories: ReturnType<typeof vi.fn>;
  };
  let notificationMock: {
    success: ReturnType<typeof vi.fn>;
    error: ReturnType<typeof vi.fn>;
    info: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    apiMock = {
      getProducts: vi.fn().mockReturnValue(of(makePage([]))),
      getProductById: vi.fn(),
      createProduct: vi.fn(),
      updateProduct: vi.fn(),
      deleteProduct: vi.fn(),
      addStock: vi.fn(),
      decrementStock: vi.fn(),
      searchProducts: vi.fn().mockReturnValue(of(makePage([]))),
      getByStockLevel: vi.fn().mockReturnValue(of(makePage([]))),
      getCategories: vi.fn().mockReturnValue(of([])),
    };

    notificationMock = {
      success: vi.fn(),
      error: vi.fn(),
      info: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [
        ProductsStore,
        { provide: ProductApi, useValue: apiMock },
        { provide: NotificationService, useValue: notificationMock },
      ],
    });

    store = TestBed.inject(ProductsStore);
  });

  it('loads products and updates pagination and KPI computed signals', () => {
    const items = [
      makeProduct({ id: 100001, stockQuantity: 25 }),
      makeProduct({ id: 100002, stockQuantity: 5 }),
      makeProduct({ id: 100003, stockQuantity: 0 }),
    ];
    apiMock.getProducts.mockReturnValue(of(makePage(items, 1, 10, 15)));

    store.loadProducts();

    expect(apiMock.getProducts).toHaveBeenCalledWith(1, 10);
    expect(store.products()).toEqual(items);
    expect(store.totalCount()).toBe(15);
    expect(store.totalPages()).toBe(2);
    expect(store.hasNextPage()).toBe(true);
    expect(store.hasPreviousPage()).toBe(false);
    expect(store.loading()).toBe(false);
    expect(store.isEmpty()).toBe(false);
    expect(store.totalStockOnPage()).toBe(30);
    expect(store.lowStockCountOnPage()).toBe(1);
    expect(store.outOfStockCountOnPage()).toBe(1);
  });

  it('switches to search mode, resets page to 1, and clears on blank query', () => {
    apiMock.getProducts.mockReturnValue(of(makePage([makeProduct()], 2, 10, 20)));
    store.setPage(2);

    store.searchByName('  Lens  ');

    expect(store.filter()).toEqual({ mode: 'search', name: 'Lens' });
    expect(store.page()).toBe(1);
    expect(store.isFiltered()).toBe(true);
    expect(apiMock.searchProducts).toHaveBeenCalledWith('Lens', 1, 10);

    store.searchByName('   ');

    expect(store.filter()).toEqual({ mode: 'all' });
    expect(store.isFiltered()).toBe(false);
    expect(apiMock.getProducts).toHaveBeenLastCalledWith(1, 10);
  });

  it('filters by stock level and clears filters cleanly', () => {
    apiMock.getProducts.mockReturnValue(of(makePage([], 3, 25, 0)));
    store.setPage(3, 25);

    apiMock.getByStockLevel.mockReturnValue(of(makePage([], 1, 25, 0)));
    store.filterByStockLevel(1, 10);

    expect(store.filter()).toEqual({ mode: 'stock-level', min: 1, max: 10 });
    expect(store.page()).toBe(1);
    expect(apiMock.getByStockLevel).toHaveBeenCalledWith(1, 10, 1, 25);

    apiMock.getByStockLevel.mockReturnValue(of(makePage([], 2, 25, 30)));
    store.setPage(2);
    expect(apiMock.getByStockLevel).toHaveBeenLastCalledWith(1, 10, 2, 25);

    apiMock.getProducts.mockReturnValue(of(makePage([], 1, 25, 0)));
    store.clearFilters();
    expect(store.filter()).toEqual({ mode: 'all' });
    expect(store.page()).toBe(1);
    expect(apiMock.getProducts).toHaveBeenLastCalledWith(1, 25);
  });

  it('caches categories after the first load unless force is true', async () => {
    const initial: CategoryResponse[] = [{ id: 1, name: 'Optics', description: null }];
    const refreshed: CategoryResponse[] = [
      { id: 1, name: 'Optics', description: null },
      { id: 2, name: 'Cases', description: 'Protective cases' },
    ];
    apiMock.getCategories
      .mockReturnValueOnce(of(initial))
      .mockReturnValueOnce(of(refreshed));

    await store.loadCategories();
    await store.loadCategories();

    expect(apiMock.getCategories).toHaveBeenCalledTimes(1);
    expect(store.categories()).toEqual(initial);

    await store.loadCategories(true);

    expect(apiMock.getCategories).toHaveBeenCalledTimes(2);
    expect(store.categories()).toEqual(refreshed);
  });

  it('loads product detail by id and keeps matching list item in sync', async () => {
    const stale = makeProduct({ id: 100001, stockQuantity: 10 });
    const fresh = makeProduct({ id: 100001, stockQuantity: 18 });
    apiMock.getProducts.mockReturnValue(of(makePage([stale])));
    store.loadProducts();

    apiMock.getProductById.mockReturnValue(of(fresh));
    const loaded = await store.loadProductById(100001);

    expect(loaded).toEqual(fresh);
    expect(store.selectedProduct()).toEqual(fresh);
    expect(store.products()[0].stockQuantity).toBe(18);
    expect(store.detailLoading()).toBe(false);
    expect(store.detailError()).toBeNull();
  });

  it('creates a product, reloads list, and notifies', async () => {
    const request: CreateProductRequest = {
      name: 'New Product',
      description: null,
      sku: 'NEW-1',
      price: 50,
      stockQuantity: 12,
      categoryId: null,
    };
    const created = makeProduct({ id: 100042, name: 'New Product' });
    apiMock.createProduct.mockReturnValue(of(created));

    const result = await store.createProduct(request);

    expect(result).toEqual(created);
    expect(store.mutating()).toBe(false);
    expect(notificationMock.success).toHaveBeenCalledWith('Product #100042 created.');
    expect(apiMock.getProducts).toHaveBeenCalledTimes(1);
  });

  it('updates a product and patches both list and selectedProduct', async () => {
    const original = makeProduct({ id: 100001, name: 'Old' });
    const updated = makeProduct({ id: 100001, name: 'Updated', rowVersion: 'v2' });
    apiMock.getProducts.mockReturnValue(of(makePage([original])));
    apiMock.getProductById.mockReturnValue(of(original));
    store.loadProducts();
    await store.loadProductById(100001);

    const request: UpdateProductRequest = {
      name: 'Updated',
      description: original.description,
      sku: original.sku,
      price: original.price,
      stockQuantity: original.stockQuantity,
      categoryId: original.categoryId,
      rowVersion: original.rowVersion,
    };
    apiMock.updateProduct.mockReturnValue(of(updated));

    await store.updateProduct(100001, request);

    expect(store.products()[0]).toEqual(updated);
    expect(store.selectedProduct()).toEqual(updated);
    expect(notificationMock.success).toHaveBeenCalledWith('Product updated.');
  });

  it('deletes the last item on page > 1, decrements page, and reloads', async () => {
    const onlyItemOnPage2 = makeProduct({ id: 100011 });
    apiMock.getProducts.mockReturnValueOnce(of(makePage([onlyItemOnPage2], 2, 10, 11)));
    store.setPage(2);

    apiMock.deleteProduct.mockReturnValue(of(void 0));
    apiMock.getProducts.mockReturnValueOnce(of(makePage([], 1, 10, 10)));
    await store.deleteProduct(100011);

    expect(store.page()).toBe(1);
    expect(notificationMock.success).toHaveBeenCalledWith('Product deleted.');
    expect(apiMock.getProducts).toHaveBeenLastCalledWith(1, 10);
  });

  it('adds and decrements stock and updates both list and selectedProduct', async () => {
    const initial = makeProduct({ id: 100001, stockQuantity: 20 });
    const afterAdd = makeProduct({ id: 100001, stockQuantity: 30 });
    const afterDecrement = makeProduct({ id: 100001, stockQuantity: 24 });

    apiMock.getProducts.mockReturnValue(of(makePage([initial])));
    apiMock.getProductById.mockReturnValue(of(initial));
    store.loadProducts();
    await store.loadProductById(100001);

    apiMock.addStock.mockReturnValue(of(afterAdd));
    await store.addStock(100001, 10);
    expect(store.products()[0].stockQuantity).toBe(30);
    expect(store.selectedProduct()?.stockQuantity).toBe(30);
    expect(notificationMock.success).toHaveBeenCalledWith('Added 10 units to stock.');

    apiMock.decrementStock.mockReturnValue(of(afterDecrement));
    await store.decrementStock(100001, 6);
    expect(store.products()[0].stockQuantity).toBe(24);
    expect(store.selectedProduct()?.stockQuantity).toBe(24);
    expect(notificationMock.success).toHaveBeenCalledWith('Removed 6 units from stock.');
  });

  it('captures list load errors in error signal without breaking subsequent loads', () => {
    const apiError = new ApiError({
      status: 500,
      title: 'Server Error',
      detail: 'Database unavailable',
    });
    apiMock.getProducts.mockReturnValueOnce(throwError(() => apiError));

    store.loadProducts();

    expect(store.error()).toBe(apiError);
    expect(store.loading()).toBe(false);

    const recovered = makePage([makeProduct()]);
    apiMock.getProducts.mockReturnValueOnce(of(recovered));

    store.loadProducts();

    expect(store.error()).toBeNull();
    expect(store.products()).toEqual(recovered.items);
  });

  it('clears mutating and rethrows ApiError on conflict failures', async () => {
    const conflict = new ApiError({
      status: 409,
      title: 'Conflict',
      detail: 'Insufficient stock available.',
    });
    apiMock.decrementStock.mockReturnValue(throwError(() => conflict));

    await expect(store.decrementStock(100001, 999)).rejects.toBe(conflict);
    expect(store.mutating()).toBe(false);
    expect(notificationMock.success).not.toHaveBeenCalled();
  });
});
