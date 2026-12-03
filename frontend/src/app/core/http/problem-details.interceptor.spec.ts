import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ApiError } from './api-error.model';
import { problemDetailsInterceptor } from './problem-details.interceptor';

describe('problemDetailsInterceptor', () => {
  let http: HttpClient;
  let httpTesting: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([problemDetailsInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    http = TestBed.inject(HttpClient);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTesting.verify();
  });

  it('normalizes 400 validation ProblemDetails with field errors', () => {
    let capturedError: unknown;

    http.post('/api/products', {}).subscribe({
      error: (err) => {
        capturedError = err;
      },
    });

    const req = httpTesting.expectOne('/api/products');
    req.flush(
      {
        title: 'One or more validation errors occurred.',
        status: 400,
        errors: {
          Name: ['Product name is required.'],
          Price: ['Product price must be greater than or equal to zero.'],
        },
      },
      { status: 400, statusText: 'Bad Request' },
    );

    expect(capturedError).toBeInstanceOf(ApiError);
    const apiError = capturedError as ApiError;
    expect(apiError.status).toBe(400);
    expect(apiError.isValidationError).toBe(true);
    expect(apiError.isConflict).toBe(false);
    expect(apiError.fieldErrors['Name']).toEqual(['Product name is required.']);
    expect(apiError.fieldErrors['Price']).toEqual([
      'Product price must be greater than or equal to zero.',
    ]);
    expect(apiError.detail).toBe('Product name is required.');
  });

  it('normalizes 404 Not Found ProblemDetails', () => {
    let capturedError: unknown;

    http.get('/api/products/999999').subscribe({
      error: (err) => {
        capturedError = err;
      },
    });

    const req = httpTesting.expectOne('/api/products/999999');
    req.flush(
      {
        title: 'Resource Not Found',
        status: 404,
        detail: 'Product with ID 999999 was not found.',
        errorCode: 'Products.NotFound',
      },
      { status: 404, statusText: 'Not Found' },
    );

    expect(capturedError).toBeInstanceOf(ApiError);
    const apiError = capturedError as ApiError;
    expect(apiError.status).toBe(404);
    expect(apiError.isNotFound).toBe(true);
    expect(apiError.title).toBe('Resource Not Found');
    expect(apiError.detail).toBe('Product with ID 999999 was not found.');
    expect(apiError.errorCode).toBe('Products.NotFound');
  });

  it('normalizes 409 Conflict ProblemDetails', () => {
    let capturedError: unknown;

    http.post('/api/products/100000/decrement-stock/50', null).subscribe({
      error: (err) => {
        capturedError = err;
      },
    });

    const req = httpTesting.expectOne('/api/products/100000/decrement-stock/50');
    req.flush(
      {
        title: 'Conflict',
        status: 409,
        detail: 'Insufficient stock available.',
        errorCode: 'Products.InsufficientStock',
      },
      { status: 409, statusText: 'Conflict' },
    );

    expect(capturedError).toBeInstanceOf(ApiError);
    const apiError = capturedError as ApiError;
    expect(apiError.status).toBe(409);
    expect(apiError.isConflict).toBe(true);
    expect(apiError.detail).toBe('Insufficient stock available.');
  });

  it('normalizes 500 unexpected server errors with non-JSON body', () => {
    let capturedError: unknown;

    http.get('/api/products').subscribe({
      error: (err) => {
        capturedError = err;
      },
    });

    const req = httpTesting.expectOne('/api/products');
    req.flush('Internal failure', { status: 500, statusText: 'Internal Server Error' });

    expect(capturedError).toBeInstanceOf(ApiError);
    const apiError = capturedError as ApiError;
    expect(apiError.status).toBe(500);
    expect(apiError.title).toBe('Server Error');
    expect(apiError.detail).toBe('Internal failure');
  });

  it('normalizes status 0 network errors', () => {
    let capturedError: unknown;

    http.get('/api/products').subscribe({
      error: (err) => {
        capturedError = err;
      },
    });

    const req = httpTesting.expectOne('/api/products');
    req.error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' });

    expect(capturedError).toBeInstanceOf(ApiError);
    const apiError = capturedError as ApiError;
    expect(apiError.status).toBe(0);
    expect(apiError.isNetworkError).toBe(true);
    expect(apiError.title).toBe('Network Error');
  });
});
