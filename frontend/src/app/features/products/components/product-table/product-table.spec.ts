import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ProductResponse } from '../../models/product.models';
import { ProductTable } from './product-table';

describe('ProductTable', () => {
  const sampleProduct: ProductResponse = {
    id: 100001,
    name: 'Precision Lens',
    description: 'Anti-reflective lens',
    sku: 'OPT-1001',
    price: 199.5,
    stockQuantity: 18,
    categoryId: 1,
    categoryName: 'Optics',
    rowVersion: 'v1',
    createdAtUtc: '2026-12-01T10:00:00Z',
    updatedAtUtc: null,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProductTable],
      providers: [provideRouter([])],
    }).compileComponents();
  });

  it('renders product details and stock badge', async () => {
    const fixture = TestBed.createComponent(ProductTable);
    fixture.componentRef.setInput('products', [sampleProduct]);
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('#100001');
    expect(text).toContain('Precision Lens');
    expect(text).toContain('OPT-1001');
    expect(text).toContain('Optics');
    expect(text).toContain('18');
    expect(text).toContain('In stock');
  });

  it('emits adjustStock, edit, and delete events from row actions', async () => {
    const fixture = TestBed.createComponent(ProductTable);
    fixture.componentRef.setInput('products', [sampleProduct]);
    await fixture.whenStable();

    const emitted = {
      adjust: [] as ProductResponse[],
      edit: [] as ProductResponse[],
      delete: [] as ProductResponse[],
    };
    fixture.componentInstance.adjustStock.subscribe((p) => emitted.adjust.push(p));
    fixture.componentInstance.edit.subscribe((p) => emitted.edit.push(p));
    fixture.componentInstance.delete.subscribe((p) => emitted.delete.push(p));

    const root = fixture.nativeElement as HTMLElement;
    (root.querySelector('button[aria-label="Adjust stock for Precision Lens"]') as HTMLButtonElement).click();
    (root.querySelector('button[aria-label="Edit Precision Lens"]') as HTMLButtonElement).click();
    (root.querySelector('button[aria-label="Delete Precision Lens"]') as HTMLButtonElement).click();

    expect(emitted.adjust).toEqual([sampleProduct]);
    expect(emitted.edit).toEqual([sampleProduct]);
    expect(emitted.delete).toEqual([sampleProduct]);
  });
});
