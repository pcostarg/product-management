import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { ApiError } from '../../../../core/http/api-error.model';
import { ProductsStore } from '../../data-access/products-store';
import { CategoryResponse } from '../../models/category.models';
import { ProductResponse } from '../../models/product.models';
import { ProductFormDialog, ProductFormDialogData } from './product-form-dialog';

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
    rowVersion: 'v1-token',
    createdAtUtc: '2026-12-01T10:00:00Z',
    updatedAtUtc: null,
    ...overrides,
  };
}

describe('ProductFormDialog', () => {
  const categories: CategoryResponse[] = [
    { id: 1, name: 'Optics', description: null },
    { id: 2, name: 'Frames', description: null },
  ];

  let storeMock: {
    createProduct: ReturnType<typeof vi.fn>;
    updateProduct: ReturnType<typeof vi.fn>;
    loadProductById: ReturnType<typeof vi.fn>;
    detailError: ReturnType<typeof vi.fn>;
  };
  let dialogRefMock: { close: ReturnType<typeof vi.fn> };

  function setup(data: ProductFormDialogData) {
    storeMock = {
      createProduct: vi.fn(),
      updateProduct: vi.fn(),
      loadProductById: vi.fn(),
      detailError: vi.fn().mockReturnValue(null),
    };
    dialogRefMock = { close: vi.fn() };

    TestBed.configureTestingModule({
      imports: [ProductFormDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: data },
        { provide: MatDialogRef, useValue: dialogRefMock },
        { provide: ProductsStore, useValue: storeMock },
      ],
    });

    return TestBed.createComponent(ProductFormDialog);
  }

  it('validates required name and submits trimmed payload in create mode', async () => {
    const fixture = setup({ mode: 'create', categories });
    await fixture.whenStable();

    const root = fixture.nativeElement as HTMLElement;
    const form = root.querySelector('form') as HTMLFormElement;
    form.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(storeMock.createProduct).not.toHaveBeenCalled();

    const nameInput = root.querySelector('input[formControlName="name"]') as HTMLInputElement;
    const skuInput = root.querySelector('input[formControlName="sku"]') as HTMLInputElement;
    const priceInput = root.querySelector('input[formControlName="price"]') as HTMLInputElement;
    const stockInput = root.querySelector(
      'input[formControlName="stockQuantity"]',
    ) as HTMLInputElement;

    nameInput.value = '  New Optical Lens  ';
    nameInput.dispatchEvent(new Event('input'));
    skuInput.value = '  OPT-200  ';
    skuInput.dispatchEvent(new Event('input'));
    priceInput.value = '89.99';
    priceInput.dispatchEvent(new Event('input'));
    stockInput.value = '12';
    stockInput.dispatchEvent(new Event('input'));

    const created = makeProduct({ id: 100050, name: 'New Optical Lens' });
    storeMock.createProduct.mockResolvedValue(created);

    form.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(storeMock.createProduct).toHaveBeenCalledWith({
      name: 'New Optical Lens',
      description: null,
      sku: 'OPT-200',
      price: 89.99,
      stockQuantity: 12,
      categoryId: null,
    });
    expect(dialogRefMock.close).toHaveBeenCalledWith(created);
  });

  it('pre-populates fields and sends rowVersion in edit mode', async () => {
    const product = makeProduct();
    const fixture = setup({ mode: 'edit', product, categories });
    await fixture.whenStable();

    const updated = makeProduct({ name: 'Precision Lens Pro', rowVersion: 'v2-token' });
    storeMock.updateProduct.mockResolvedValue(updated);

    const root = fixture.nativeElement as HTMLElement;
    const nameInput = root.querySelector('input[formControlName="name"]') as HTMLInputElement;
    expect(nameInput.value).toBe('Precision Lens');

    nameInput.value = 'Precision Lens Pro';
    nameInput.dispatchEvent(new Event('input'));

    const form = root.querySelector('form') as HTMLFormElement;
    form.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(storeMock.updateProduct).toHaveBeenCalledWith(100001, {
      name: 'Precision Lens Pro',
      description: 'Anti-reflective optical lens',
      sku: 'OPT-1001',
      price: 199.5,
      stockQuantity: 15,
      categoryId: 1,
      rowVersion: 'v1-token',
    });
    expect(dialogRefMock.close).toHaveBeenCalledWith(updated);
  });

  it('maps 400 validation fieldErrors onto matching form controls', async () => {
    const fixture = setup({ mode: 'create', categories });
    await fixture.whenStable();

    storeMock.createProduct.mockRejectedValue(
      new ApiError({
        status: 400,
        title: 'Validation Error',
        detail: 'One or more validation errors occurred.',
        fieldErrors: {
          Sku: ['SKU format is invalid.'],
        },
      }),
    );

    const root = fixture.nativeElement as HTMLElement;
    const nameInput = root.querySelector('input[formControlName="name"]') as HTMLInputElement;
    nameInput.value = 'Valid Name';
    nameInput.dispatchEvent(new Event('input'));

    const form = root.querySelector('form') as HTMLFormElement;
    form.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(dialogRefMock.close).not.toHaveBeenCalled();
    expect(root.textContent).toContain('SKU format is invalid.');
  });

  it('shows 409 concurrency conflict banner and reloads latest product', async () => {
    const product = makeProduct();
    const fixture = setup({ mode: 'edit', product, categories });
    await fixture.whenStable();

    storeMock.updateProduct.mockRejectedValue(
      new ApiError({
        status: 409,
        title: 'Conflict',
        detail: "Product '100001' was modified by another request. Please refresh and try again.",
        errorCode: 'Products.ConcurrencyConflict',
      }),
    );

    const root = fixture.nativeElement as HTMLElement;
    const form = root.querySelector('form') as HTMLFormElement;
    form.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    const alert = root.querySelector('[role="alert"]');
    expect(alert?.textContent).toContain('modified by another request');

    const latest = makeProduct({ name: 'Server Updated Name', rowVersion: 'v3-token' });
    storeMock.loadProductById.mockResolvedValue(latest);

    const reloadBtn = alert?.querySelector('button') as HTMLButtonElement;
    reloadBtn.click();
    await fixture.whenStable();

    expect(storeMock.loadProductById).toHaveBeenCalledWith(100001);
    expect(root.querySelector('[role="alert"]')).toBeNull();
    const nameInput = root.querySelector('input[formControlName="name"]') as HTMLInputElement;
    expect(nameInput.value).toBe('Server Updated Name');
  });
});
