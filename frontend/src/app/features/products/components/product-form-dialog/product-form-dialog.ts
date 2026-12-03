import { Component, inject, signal } from '@angular/core';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { ApiError } from '../../../../core/http/api-error.model';
import { ProductsStore } from '../../data-access/products-store';
import { CategoryResponse } from '../../models/category.models';
import { PRODUCT_CONSTRAINTS, ProductResponse } from '../../models/product.models';

export interface ProductFormDialogData {
  readonly mode: 'create' | 'edit';
  readonly product?: ProductResponse;
  readonly categories: readonly CategoryResponse[];
}

function nonBlankValidator(control: AbstractControl): ValidationErrors | null {
  if (typeof control.value !== 'string' || control.value.trim().length === 0) {
    return { required: true };
  }
  return null;
}

@Component({
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
  ],
  selector: 'app-product-form-dialog',
  styleUrl: './product-form-dialog.scss',
  templateUrl: './product-form-dialog.html',
})
export class ProductFormDialog {
  protected readonly data = inject<ProductFormDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<ProductFormDialog, ProductResponse | undefined>);
  private readonly store = inject(ProductsStore);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly constraints = PRODUCT_CONSTRAINTS;
  protected readonly submitting = signal(false);
  protected readonly reloading = signal(false);
  protected readonly serverError = signal<string | null>(null);
  protected readonly isConcurrencyConflict = signal(false);
  private readonly currentRowVersion = signal<string | null>(
    this.data.product?.rowVersion ?? null,
  );

  protected readonly form = this.fb.group({
    name: [
      this.data.product?.name ?? '',
      [nonBlankValidator, Validators.maxLength(PRODUCT_CONSTRAINTS.MAX_NAME_LENGTH)],
    ],
    description: this.fb.control<string | null>(this.data.product?.description ?? null, [
      Validators.maxLength(PRODUCT_CONSTRAINTS.MAX_DESCRIPTION_LENGTH),
    ]),
    sku: this.fb.control<string | null>(this.data.product?.sku ?? null, [
      Validators.maxLength(PRODUCT_CONSTRAINTS.MAX_SKU_LENGTH),
    ]),
    price: [this.data.product?.price ?? 0, [Validators.required, Validators.min(0)]],
    stockQuantity: [
      this.data.product?.stockQuantity ?? 0,
      [Validators.required, Validators.min(0), Validators.pattern(/^\d+$/)],
    ],
    categoryId: this.fb.control<number | null>(this.data.product?.categoryId ?? null),
  });

  protected get isEditMode(): boolean {
    return this.data.mode === 'edit';
  }

  protected onCancel(): void {
    this.dialogRef.close();
  }

  protected async onSubmit(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.serverError.set(null);
    this.isConcurrencyConflict.set(false);

    const raw = this.form.getRawValue();
    const payload = {
      name: raw.name.trim(),
      description: this.normalizeOptional(raw.description),
      sku: this.normalizeOptional(raw.sku),
      price: Number(raw.price),
      stockQuantity: Number(raw.stockQuantity),
      categoryId: raw.categoryId,
    };

    try {
      const saved =
        this.isEditMode && this.data.product
          ? await this.store.updateProduct(this.data.product.id, {
              ...payload,
              rowVersion: this.currentRowVersion(),
            })
          : await this.store.createProduct(payload);

      this.dialogRef.close(saved);
    } catch (err: unknown) {
      this.handleSubmitError(err);
    } finally {
      this.submitting.set(false);
    }
  }

  protected async onReloadLatest(): Promise<void> {
    if (!this.data.product) {
      return;
    }

    this.reloading.set(true);
    try {
      const latest = await this.store.loadProductById(this.data.product.id);
      if (!latest) {
        this.isConcurrencyConflict.set(false);
        this.serverError.set(
          this.store.detailError()?.detail ?? 'Unable to reload the latest product.',
        );
        return;
      }

      this.form.patchValue({
        name: latest.name,
        description: latest.description,
        sku: latest.sku,
        price: latest.price,
        stockQuantity: latest.stockQuantity,
        categoryId: latest.categoryId,
      });
      this.form.markAsPristine();
      this.currentRowVersion.set(latest.rowVersion);
      this.serverError.set(null);
      this.isConcurrencyConflict.set(false);
    } finally {
      this.reloading.set(false);
    }
  }

  private handleSubmitError(err: unknown): void {
    if (!(err instanceof ApiError)) {
      this.serverError.set('An unexpected error occurred while saving the product.');
      return;
    }

    if (err.isValidationError && Object.keys(err.fieldErrors).length > 0) {
      const unmappedMessages = this.applyFieldErrors(err.fieldErrors);
      if (unmappedMessages.length > 0) {
        this.serverError.set(unmappedMessages.join(' '));
      }
      return;
    }

    if (
      this.isEditMode &&
      err.isConflict &&
      (err.errorCode === 'Products.ConcurrencyConflict' ||
        err.detail.toLowerCase().includes('modified'))
    ) {
      this.isConcurrencyConflict.set(true);
      this.serverError.set(err.detail);
      return;
    }

    this.serverError.set(err.detail);
  }

  private applyFieldErrors(fieldErrors: Readonly<Record<string, readonly string[]>>): string[] {
    const controlMap: Record<string, AbstractControl> = {
      name: this.form.controls.name,
      description: this.form.controls.description,
      sku: this.form.controls.sku,
      price: this.form.controls.price,
      stockquantity: this.form.controls.stockQuantity,
      categoryid: this.form.controls.categoryId,
    };

    const unmapped: string[] = [];
    for (const [key, messages] of Object.entries(fieldErrors)) {
      const control = controlMap[key.toLowerCase()];
      if (control && messages.length > 0) {
        control.setErrors({ server: messages[0] });
        control.markAsTouched();
      } else {
        unmapped.push(...messages);
      }
    }
    return unmapped;
  }

  private normalizeOptional(value: string | null): string | null {
    if (value === null) {
      return null;
    }
    const trimmed = value.trim();
    return trimmed.length > 0 ? trimmed : null;
  }
}
