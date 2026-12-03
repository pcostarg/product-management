import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideRouter } from '@angular/router';
import { ApiError } from '../../../../core/http/api-error.model';
import { NotificationService } from '../../../../core/notifications/notification.service';
import { ProductsStore } from '../../data-access/products-store';
import { ProductFilter, ProductResponse } from '../../models/product.models';
import { ProductCatalog } from './product-catalog';

function makeProduct(overrides: Partial<ProductResponse> = {}): ProductResponse {
  return {
    id: 100001,
    name: 'Optical Frame',
    description: null,
    sku: 'FRM-100',
    price: 120,
    stockQuantity: 15,
    categoryId: 1,
    categoryName: 'Frames',
    rowVersion: 'v1',
    createdAtUtc: '2026-12-01T10:00:00Z',
    updatedAtUtc: null,
    ...overrides,
  };
}

describe('ProductCatalog', () => {
  let storeMock: {
    products: ReturnType<typeof signal<readonly ProductResponse[]>>;
    page: ReturnType<typeof signal<number>>;
    pageSize: ReturnType<typeof signal<number>>;
    totalCount: ReturnType<typeof signal<number>>;
    filter: ReturnType<typeof signal<ProductFilter>>;
    loading: ReturnType<typeof signal<boolean>>;
    mutating: ReturnType<typeof signal<boolean>>;
    error: ReturnType<typeof signal<ApiError | null>>;
    isFiltered: ReturnType<typeof signal<boolean>>;
    isEmpty: ReturnType<typeof signal<boolean>>;
    totalStockOnPage: ReturnType<typeof signal<number>>;
    lowStockCountOnPage: ReturnType<typeof signal<number>>;
    outOfStockCountOnPage: ReturnType<typeof signal<number>>;
    loadProducts: ReturnType<typeof vi.fn>;
    loadCategories: ReturnType<typeof vi.fn>;
    setPage: ReturnType<typeof vi.fn>;
    searchByName: ReturnType<typeof vi.fn>;
    filterByStockLevel: ReturnType<typeof vi.fn>;
    clearFilters: ReturnType<typeof vi.fn>;
    deleteProduct: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    storeMock = {
      products: signal<readonly ProductResponse[]>([makeProduct()]),
      page: signal(1),
      pageSize: signal(10),
      totalCount: signal(12),
      filter: signal<ProductFilter>({ mode: 'all' }),
      loading: signal(false),
      mutating: signal(false),
      error: signal<ApiError | null>(null),
      isFiltered: signal(false),
      isEmpty: signal(false),
      totalStockOnPage: signal(42),
      lowStockCountOnPage: signal(2),
      outOfStockCountOnPage: signal(1),
      loadProducts: vi.fn(),
      loadCategories: vi.fn().mockResolvedValue([]),
      setPage: vi.fn(),
      searchByName: vi.fn(),
      filterByStockLevel: vi.fn(),
      clearFilters: vi.fn(),
      deleteProduct: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [ProductCatalog],
      providers: [
        provideRouter([]),
        { provide: ProductsStore, useValue: storeMock },
        { provide: MatDialog, useValue: { open: vi.fn() } },
        { provide: NotificationService, useValue: { success: vi.fn(), error: vi.fn(), info: vi.fn() } },
      ],
    }).compileComponents();
  });

  it('loads products and categories on init and renders KPI cards', async () => {
    const fixture = TestBed.createComponent(ProductCatalog);
    await fixture.whenStable();

    expect(storeMock.loadProducts).toHaveBeenCalledTimes(1);
    expect(storeMock.loadCategories).toHaveBeenCalledTimes(1);

    const kpiValues = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('.kpi-value'),
    ).map((el) => el.textContent?.trim());

    expect(kpiValues).toEqual(['12', '42', '2', '1']);
  });

  it('renders error banner and retries loadProducts when Retry is clicked', async () => {
    storeMock.error.set(
      new ApiError({
        status: 500,
        title: 'Server Error',
        detail: 'Database connection failed.',
      }),
    );

    const fixture = TestBed.createComponent(ProductCatalog);
    await fixture.whenStable();

    const root = fixture.nativeElement as HTMLElement;
    const banner = root.querySelector('.error-banner');
    expect(banner?.textContent).toContain('Server Error');
    expect(banner?.textContent).toContain('Database connection failed.');

    const retryBtn = banner?.querySelector('button') as HTMLButtonElement;
    retryBtn.click();

    expect(storeMock.loadProducts).toHaveBeenCalledTimes(2);
  });

  it('renders empty state when catalog has no products', async () => {
    storeMock.products.set([]);
    storeMock.totalCount.set(0);
    storeMock.isEmpty.set(true);

    const fixture = TestBed.createComponent(ProductCatalog);
    await fixture.whenStable();

    const empty = (fixture.nativeElement as HTMLElement).querySelector('.empty-state');
    expect(empty?.textContent).toContain('No products yet');
  });
});
