import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResponse } from '../../../core/http/paged-response.model';
import { CategoryResponse } from '../models/category.models';
import {
  CreateProductRequest,
  PRODUCT_CONSTRAINTS,
  ProductResponse,
  UpdateProductRequest,
} from '../models/product.models';

@Service()
export class ProductApi {
  private static readonly MAX_STOCK_BOUND = 2_147_483_647;

  private readonly http = inject(HttpClient);
  private readonly productsUrl = '/api/products';
  private readonly categoriesUrl = '/api/categories';

  getProducts(
    page = 1,
    pageSize: number = PRODUCT_CONSTRAINTS.DEFAULT_PAGE_SIZE,
  ): Observable<PagedResponse<ProductResponse>> {
    const params = this.buildPaginationParams(page, pageSize);
    return this.http.get<PagedResponse<ProductResponse>>(this.productsUrl, { params });
  }

  getProductById(id: number): Observable<ProductResponse> {
    return this.http.get<ProductResponse>(`${this.productsUrl}/${id}`);
  }

  createProduct(request: CreateProductRequest): Observable<ProductResponse> {
    return this.http.post<ProductResponse>(this.productsUrl, request);
  }

  updateProduct(id: number, request: UpdateProductRequest): Observable<ProductResponse> {
    return this.http.put<ProductResponse>(`${this.productsUrl}/${id}`, request);
  }

  deleteProduct(id: number): Observable<void> {
    return this.http.delete<void>(`${this.productsUrl}/${id}`);
  }

  addStock(id: number, quantity: number): Observable<ProductResponse> {
    return this.http.post<ProductResponse>(
      `${this.productsUrl}/${id}/add-to-stock/${quantity}`,
      null,
    );
  }

  decrementStock(id: number, quantity: number): Observable<ProductResponse> {
    return this.http.post<ProductResponse>(
      `${this.productsUrl}/${id}/decrement-stock/${quantity}`,
      null,
    );
  }

  searchProducts(
    name: string,
    page = 1,
    pageSize: number = PRODUCT_CONSTRAINTS.DEFAULT_PAGE_SIZE,
  ): Observable<PagedResponse<ProductResponse>> {
    const params = this.buildPaginationParams(page, pageSize).set('name', name);
    return this.http.get<PagedResponse<ProductResponse>>(`${this.productsUrl}/search`, { params });
  }

  getByStockLevel(
    min: number | null,
    max: number | null,
    page = 1,
    pageSize: number = PRODUCT_CONSTRAINTS.DEFAULT_PAGE_SIZE,
  ): Observable<PagedResponse<ProductResponse>> {
    const resolvedMin = min ?? 0;
    const resolvedMax = max ?? ProductApi.MAX_STOCK_BOUND;
    const params = this.buildPaginationParams(page, pageSize)
      .set('min', resolvedMin)
      .set('max', resolvedMax);
    return this.http.get<PagedResponse<ProductResponse>>(`${this.productsUrl}/stock-level`, {
      params,
    });
  }

  getCategories(): Observable<readonly CategoryResponse[]> {
    return this.http.get<readonly CategoryResponse[]>(this.categoriesUrl);
  }

  private buildPaginationParams(page: number, pageSize: number): HttpParams {
    return new HttpParams().set('page', page).set('pageSize', pageSize);
  }
}
