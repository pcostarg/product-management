import { Routes } from '@angular/router';
import { ProductCatalog } from './pages/product-catalog/product-catalog';
import { ProductDetail } from './pages/product-detail/product-detail';

export const PRODUCTS_ROUTES: Routes = [
  {
    path: '',
    component: ProductCatalog,
    title: 'Product Catalog — Product Management',
  },
  {
    path: ':id',
    component: ProductDetail,
    title: 'Product Details — Product Management',
  },
];
