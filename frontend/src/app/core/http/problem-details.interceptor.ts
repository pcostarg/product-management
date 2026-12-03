import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';
import { parseApiError } from './api-error.model';

/**
 * Normalizes backend RFC 7807 ProblemDetails and network errors into typed ApiError instances.
 */
export const problemDetailsInterceptor: HttpInterceptorFn = (req, next) =>
  next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        return throwError(() => parseApiError(error));
      }
      return throwError(() => error);
    }),
  );
