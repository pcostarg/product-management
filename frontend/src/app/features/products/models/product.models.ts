export const PRODUCT_CONSTRAINTS = {
  MAX_NAME_LENGTH: 200,
  MAX_DESCRIPTION_LENGTH: 1000,
  MAX_SKU_LENGTH: 50,
  LOW_STOCK_THRESHOLD: 10,
  DEFAULT_PAGE_SIZE: 10,
  PAGE_SIZE_OPTIONS: [5, 10, 25, 50] as const,
} as const;

export interface ProductResponse {
  readonly id: number;
  readonly name: string;
  readonly description: string | null;
  readonly sku: string | null;
  readonly price: number;
  readonly stockQuantity: number;
  readonly categoryId: number | null;
  readonly categoryName: string | null;
  readonly rowVersion: string;
  readonly createdAtUtc: string;
  readonly updatedAtUtc: string | null;
}

export interface CreateProductRequest {
  readonly name: string;
  readonly description: string | null;
  readonly sku: string | null;
  readonly price: number;
  readonly stockQuantity: number;
  readonly categoryId: number | null;
}

export interface UpdateProductRequest {
  readonly name: string;
  readonly description: string | null;
  readonly sku: string | null;
  readonly price: number;
  readonly stockQuantity: number;
  readonly categoryId: number | null;
  readonly rowVersion: string | null;
}

export type ProductFilter =
  | { readonly mode: 'all' }
  | { readonly mode: 'search'; readonly name: string }
  | { readonly mode: 'stock-level'; readonly min: number | null; readonly max: number | null };
