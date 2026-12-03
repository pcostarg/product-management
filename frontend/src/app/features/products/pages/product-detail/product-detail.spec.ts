import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideRouter } from '@angular/router';
import { ApiError } from '../../../../core/http/api-error.model';
import { NotificationService } from '../../../../core/notifications/notification.service';
import { ProductsStore } from '../../data-access/products-store';
import { ProductResponse } from '../../models/product.models';
import { ProductDetail } from './product-detail';

function makeProduct(overrides: Partial<ProductResponse> = {}): ProductResponse {
  return {
    id: 100001,
    name: 'Precision Lens',
    description: 'Anti-reflective optical lens',
    sku: 'OPT-1001',
    price: 199.5,
    stockQuantity: 15,
    categoryId: 1,
    categoryName: 'Optics',
    rowVersion: 'v1',
    createdAtUtc: '2026-12-01T10:00:00Z',
    updatedAtUtc: null,
    ...overrides,
  };
}

describe('ProductDetail', () => {
  let storeMock: {
    selectedProduct: ReturnType<typeof signal<ProductResponse | null>>;
    detailLoading: ReturnType<typeof signal<boolean>>;
    detailError: ReturnType<typeof signal<ApiError | null>>;
    mutating: ReturnType<typeof signal<boolean>>;
    categories: ReturnType<typeof signal<readonly []>>;
    loadProductById: ReturnType<typeof vi.fn>;
    loadCategories: ReturnType<typeof vi.fn>;
    clearSelectedProduct: ReturnType<typeof vi.fn>;
    addStock: ReturnType<typeof vi.fn>;
    decrementStock: ReturnType<typeof vi.fn>;
    deleteProduct: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    storeMock = {
      selectedProduct: signal<ProductResponse | null>(makeProduct()),
      detailLoading: signal(false),
      detailError: signal<ApiError | null>(null),
      mutating: signal(false),
      categories: signal<readonly []>([]),
      loadProductById: vi.fn().mockResolvedValue(makeProduct()),
      loadCategories: vi.fn().mockResolvedValue([]),
      clearSelectedProduct: vi.fn(),
      addStock: vi.fn().mockResolvedValue(makeProduct({ stockQuantity: 16 })),
      decrementStock: vi.fn(),
      deleteProduct: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [ProductDetail],
      providers: [
        provideRouter([]),
        { provide: ProductsStore, useValue: storeMock },
        { provide: MatDialog, useValue: { open: vi.fn() } },
        { provide: NotificationService, useValue: { success: vi.fn(), error: vi.fn(), info: vi.fn() } },
      ],
    }).compileComponents();
  });

  it('loads product by route id and renders metadata and stock badge', async () => {
    const fixture = TestBed.createComponent(ProductDetail);
    fixture.componentRef.setInput('id', '100001');
    await fixture.whenStable();

    expect(storeMock.loadProductById).toHaveBeenCalledWith(100001);
    expect(storeMock.loadCategories).toHaveBeenCalled();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('#100001');
    expect(text).toContain('Precision Lens');
    expect(text).toContain('OPT-1001');
    expect(text).toContain('15');
    expect(text).toContain('In stock');
  });

  it('renders error card when detailError is present', async () => {
    storeMock.selectedProduct.set(null);
    storeMock.detailError.set(
      new ApiError({
        status: 404,
        title: 'Resource Not Found',
        detail: "Product with ID '999999' was not found.",
      }),
    );

    const fixture = TestBed.createComponent(ProductDetail);
    fixture.componentRef.setInput('id', '999999');
    await fixture.whenStable();

    const alert = (fixture.nativeElement as HTMLElement).querySelector('[role="alert"]');
    expect(alert?.textContent).toContain('Resource Not Found');
    expect(alert?.textContent).toContain("Product with ID '999999' was not found.");
  });

  it('calls store.addStock when quick +1 button is clicked', async () => {
    const fixture = TestBed.createComponent(ProductDetail);
    fixture.componentRef.setInput('id', '100001');
    await fixture.whenStable();

    const buttons = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('.quick-stock-buttons button'),
    ) as HTMLButtonElement[];
    const plusOneBtn = buttons.find((b) => b.textContent?.trim() === '+1');
    expect(plusOneBtn).toBeTruthy();

    plusOneBtn?.click();
    await fixture.whenStable();

    expect(storeMock.addStock).toHaveBeenCalledWith(100001, 1);
  });
});
