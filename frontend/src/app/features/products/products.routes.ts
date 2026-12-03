import { Routes } from '@angular/router';
import { ProductCatalog } from './pages/product-catalog/product-catalog';

export const PRODUCTS_ROUTES: Routes = [
  {
    path: '',
    component: ProductCatalog,
    title: 'Product Catalog — Product Management',
  },
];
