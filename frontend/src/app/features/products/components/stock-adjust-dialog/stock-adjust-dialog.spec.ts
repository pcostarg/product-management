import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { ApiError } from '../../../../core/http/api-error.model';
import { ProductsStore } from '../../data-access/products-store';
import { ProductResponse } from '../../models/product.models';
import { StockAdjustDialog, StockAdjustDialogData } from './stock-adjust-dialog';

function makeProduct(stockQuantity = 20): ProductResponse {
  return {
    id: 100001,
    name: 'Precision Lens',
    description: null,
    sku: 'OPT-1001',
    price: 199.5,
    stockQuantity,
    categoryId: 1,
    categoryName: 'Optics',
    rowVersion: 'v1',
    createdAtUtc: '2026-12-01T10:00:00Z',
    updatedAtUtc: null,
  };
}

describe('StockAdjustDialog', () => {
  let storeMock: {
    addStock: ReturnType<typeof vi.fn>;
    decrementStock: ReturnType<typeof vi.fn>;
  };
  let dialogRefMock: { close: ReturnType<typeof vi.fn> };

  function setup(data: StockAdjustDialogData) {
    storeMock = {
      addStock: vi.fn(),
      decrementStock: vi.fn(),
    };
    dialogRefMock = { close: vi.fn() };

    TestBed.configureTestingModule({
      imports: [StockAdjustDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: data },
        { provide: MatDialogRef, useValue: dialogRefMock },
        { provide: ProductsStore, useValue: storeMock },
      ],
    });

    return TestBed.createComponent(StockAdjustDialog);
  }

  it('calls addStock and closes dialog with updated product', async () => {
    const product = makeProduct(20);
    const updated = makeProduct(25);

    const fixture = setup({ product, initialAction: 'add' });
    storeMock.addStock.mockResolvedValue(updated);
    await fixture.whenStable();

    const root = fixture.nativeElement as HTMLElement;
    const qtyInput = root.querySelector('input[formControlName="quantity"]') as HTMLInputElement;
    qtyInput.value = '5';
    qtyInput.dispatchEvent(new Event('input'));
    await fixture.whenStable();

    expect(root.querySelector('.stock-preview')?.textContent).toContain('25');

    const form = root.querySelector('form') as HTMLFormElement;
    form.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(storeMock.addStock).toHaveBeenCalledWith(100001, 5);
    expect(dialogRefMock.close).toHaveBeenCalledWith(updated);
  });

  it('calls decrementStock and shows 409 insufficient stock error inline without closing', async () => {
    const product = makeProduct(3);

    const fixture = setup({ product, initialAction: 'decrement' });
    storeMock.decrementStock.mockRejectedValue(
      new ApiError({
        status: 409,
        title: 'Conflict',
        detail: "Product '100001' has only 3 unit(s) in stock, cannot decrement by 10.",
        errorCode: 'Products.InsufficientStock',
      }),
    );
    await fixture.whenStable();

    const root = fixture.nativeElement as HTMLElement;
    const qtyInput = root.querySelector('input[formControlName="quantity"]') as HTMLInputElement;
    qtyInput.value = '10';
    qtyInput.dispatchEvent(new Event('input'));
    await fixture.whenStable();

    const preview = root.querySelector('.stock-preview');
    expect(preview?.classList.contains('stock-preview--negative')).toBe(true);

    const form = root.querySelector('form') as HTMLFormElement;
    form.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(storeMock.decrementStock).toHaveBeenCalledWith(100001, 10);
    expect(dialogRefMock.close).not.toHaveBeenCalled();
    expect(root.querySelector('[role="alert"]')?.textContent).toContain(
      'cannot decrement by 10',
    );
  });
});
