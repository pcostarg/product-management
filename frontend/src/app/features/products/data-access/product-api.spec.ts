import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { PagedResponse } from '../../../core/http/paged-response.model';
import { CategoryResponse } from '../models/category.models';
import {
  CreateProductRequest,
  ProductResponse,
  UpdateProductRequest,
} from '../models/product.models';
import { ProductApi } from './product-api';

describe('ProductApi', () => {
  let api: ProductApi;
  let httpTesting: HttpTestingController;

  const sampleProduct: ProductResponse = {
    id: 100001,
    name: 'Precision Lens',
    description: 'Anti-reflective optical lens',
    sku: 'OPT-1001',
    price: 199.99,
    stockQuantity: 25,
    categoryId: 1,
    categoryName: 'Optics',
    rowVersion: 'AAAAAAAAB9E=',
    createdAtUtc: '2026-12-01T10:00:00Z',
    updatedAtUtc: null,
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    api = TestBed.inject(ProductApi);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTesting.verify();
  });

  it('requests paged products with query parameters', () => {
    const paged: PagedResponse<ProductResponse> = {
      items: [sampleProduct],
      page: 2,
      pageSize: 25,
      totalCount: 30,
      totalPages: 2,
      hasNextPage: false,
      hasPreviousPage: true,
    };

    let result: PagedResponse<ProductResponse> | undefined;
    api.getProducts(2, 25).subscribe((res) => (result = res));

    const req = httpTesting.expectOne(
      (r) =>
        r.url === '/api/products' &&
        r.params.get('page') === '2' &&
        r.params.get('pageSize') === '25',
    );
    expect(req.request.method).toBe('GET');
    req.flush(paged);

    expect(result).toEqual(paged);
  });

  it('requests a single product by id', () => {
    let result: ProductResponse | undefined;
    api.getProductById(100001).subscribe((res) => (result = res));

    const req = httpTesting.expectOne('/api/products/100001');
    expect(req.request.method).toBe('GET');
    req.flush(sampleProduct);

    expect(result).toEqual(sampleProduct);
  });

  it('creates a product with POST /api/products', () => {
    const payload: CreateProductRequest = {
      name: 'Precision Lens',
      description: 'Anti-reflective optical lens',
      sku: 'OPT-1001',
      price: 199.99,
      stockQuantity: 25,
      categoryId: 1,
    };

    let result: ProductResponse | undefined;
    api.createProduct(payload).subscribe((res) => (result = res));

    const req = httpTesting.expectOne('/api/products');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    req.flush(sampleProduct);

    expect(result).toEqual(sampleProduct);
  });

  it('updates a product with PUT /api/products/:id', () => {
    const payload: UpdateProductRequest = {
      name: 'Precision Lens Pro',
      description: null,
      sku: 'OPT-1001',
      price: 229.99,
      stockQuantity: 30,
      categoryId: 1,
      rowVersion: 'AAAAAAAAB9E=',
    };

    let result: ProductResponse | undefined;
    api.updateProduct(100001, payload).subscribe((res) => (result = res));

    const req = httpTesting.expectOne('/api/products/100001');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(payload);
    req.flush({ ...sampleProduct, name: payload.name, price: payload.price });

    expect(result?.name).toBe('Precision Lens Pro');
  });

  it('deletes a product with DELETE /api/products/:id', () => {
    let completed = false;
    api.deleteProduct(100001).subscribe(() => (completed = true));

    const req = httpTesting.expectOne('/api/products/100001');
    expect(req.request.method).toBe('DELETE');
    req.flush(null, { status: 204, statusText: 'No Content' });

    expect(completed).toBe(true);
  });

  it('adds stock via POST /api/products/:id/add-to-stock/:quantity', () => {
    let result: ProductResponse | undefined;
    api.addStock(100001, 10).subscribe((res) => (result = res));

    const req = httpTesting.expectOne('/api/products/100001/add-to-stock/10');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toBeNull();
    req.flush({ ...sampleProduct, stockQuantity: 35 });

    expect(result?.stockQuantity).toBe(35);
  });

  it('decrements stock via POST /api/products/:id/decrement-stock/:quantity', () => {
    let result: ProductResponse | undefined;
    api.decrementStock(100001, 5).subscribe((res) => (result = res));

    const req = httpTesting.expectOne('/api/products/100001/decrement-stock/5');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toBeNull();
    req.flush({ ...sampleProduct, stockQuantity: 20 });

    expect(result?.stockQuantity).toBe(20);
  });

  it('searches products by name with pagination parameters', () => {
    api.searchProducts('Lens', 1, 10).subscribe();

    const req = httpTesting.expectOne(
      (r) =>
        r.url === '/api/products/search' &&
        r.params.get('name') === 'Lens' &&
        r.params.get('page') === '1' &&
        r.params.get('pageSize') === '10',
    );
    expect(req.request.method).toBe('GET');
    req.flush({
      items: [sampleProduct],
      page: 1,
      pageSize: 10,
      totalCount: 1,
      totalPages: 1,
      hasNextPage: false,
      hasPreviousPage: false,
    });
  });

  it('filters products by stock level and defaults omitted min/max bounds', () => {
    api.getByStockLevel(5, null, 1, 10).subscribe();

    const reqMinOnly = httpTesting.expectOne(
      (r) =>
        r.url === '/api/products/stock-level' &&
        r.params.get('min') === '5' &&
        r.params.get('max') === '2147483647' &&
        r.params.get('page') === '1' &&
        r.params.get('pageSize') === '10',
    );
    expect(reqMinOnly.request.method).toBe('GET');
    reqMinOnly.flush({
      items: [],
      page: 1,
      pageSize: 10,
      totalCount: 0,
      totalPages: 0,
      hasNextPage: false,
      hasPreviousPage: false,
    });

    api.getByStockLevel(null, 20, 1, 10).subscribe();

    const reqMaxOnly = httpTesting.expectOne(
      (r) =>
        r.url === '/api/products/stock-level' &&
        r.params.get('min') === '0' &&
        r.params.get('max') === '20' &&
        r.params.get('page') === '1' &&
        r.params.get('pageSize') === '10',
    );
    expect(reqMaxOnly.request.method).toBe('GET');
    reqMaxOnly.flush({
      items: [],
      page: 1,
      pageSize: 10,
      totalCount: 0,
      totalPages: 0,
      hasNextPage: false,
      hasPreviousPage: false,
    });

    api.getByStockLevel(0, 50, 2, 20).subscribe();

    const reqBoth = httpTesting.expectOne(
      (r) =>
        r.url === '/api/products/stock-level' &&
        r.params.get('min') === '0' &&
        r.params.get('max') === '50' &&
        r.params.get('page') === '2' &&
        r.params.get('pageSize') === '20',
    );
    expect(reqBoth.request.method).toBe('GET');
    reqBoth.flush({
      items: [],
      page: 2,
      pageSize: 20,
      totalCount: 0,
      totalPages: 0,
      hasNextPage: false,
      hasPreviousPage: true,
    });
  });

  it('requests categories from GET /api/categories', () => {
    const categories: CategoryResponse[] = [
      { id: 1, name: 'Optics', description: 'Optical components' },
    ];

    let result: readonly CategoryResponse[] | undefined;
    api.getCategories().subscribe((res) => (result = res));

    const req = httpTesting.expectOne('/api/categories');
    expect(req.request.method).toBe('GET');
    req.flush(categories);

    expect(result).toEqual(categories);
  });
});
