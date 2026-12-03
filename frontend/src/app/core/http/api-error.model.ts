import { HttpErrorResponse } from '@angular/common/http';

export interface ProblemDetails {
  readonly type?: string;
  readonly title?: string;
  readonly status?: number;
  readonly detail?: string;
  readonly instance?: string;
  readonly errorCode?: string;
  readonly errors?: Readonly<Record<string, readonly string[]>>;
}

export class ApiError extends Error {
  readonly status: number;
  readonly title: string;
  readonly detail: string;
  readonly errorCode?: string;
  readonly fieldErrors: Readonly<Record<string, readonly string[]>>;

  constructor(params: {
    status: number;
    title: string;
    detail: string;
    errorCode?: string;
    fieldErrors?: Readonly<Record<string, readonly string[]>>;
  }) {
    super(params.detail);
    this.name = 'ApiError';
    this.status = params.status;
    this.title = params.title;
    this.detail = params.detail;
    this.errorCode = params.errorCode;
    this.fieldErrors = params.fieldErrors ?? {};
  }

  get isValidationError(): boolean {
    return this.status === 400;
  }

  get isNotFound(): boolean {
    return this.status === 404;
  }

  get isConflict(): boolean {
    return this.status === 409;
  }

  get isNetworkError(): boolean {
    return this.status === 0;
  }
}

function isProblemDetailsBody(body: unknown): body is ProblemDetails {
  if (typeof body !== 'object' || body === null) {
    return false;
  }

  const candidate = body as Record<string, unknown>;
  return (
    typeof candidate['title'] === 'string' ||
    typeof candidate['detail'] === 'string' ||
    typeof candidate['status'] === 'number' ||
    typeof candidate['errors'] === 'object'
  );
}

function extractFieldErrors(
  errors: unknown,
): Readonly<Record<string, readonly string[]>> {
  if (typeof errors !== 'object' || errors === null) {
    return {};
  }

  const normalized: Record<string, readonly string[]> = {};
  for (const [key, value] of Object.entries(errors)) {
    if (Array.isArray(value)) {
      const messages = value.filter((item): item is string => typeof item === 'string');
      if (messages.length > 0) {
        normalized[key] = messages;
      }
    }
  }
  return normalized;
}

function firstValidationMessage(
  fieldErrors: Readonly<Record<string, readonly string[]>>,
): string | undefined {
  for (const messages of Object.values(fieldErrors)) {
    if (messages.length > 0) {
      return messages[0];
    }
  }
  return undefined;
}

export function parseApiError(error: HttpErrorResponse): ApiError {
  if (error.status === 0) {
    return new ApiError({
      status: 0,
      title: 'Network Error',
      detail: 'Unable to reach the server. Please verify the API is running and try again.',
    });
  }

  if (isProblemDetailsBody(error.error)) {
    const problem = error.error;
    const status = typeof problem.status === 'number' ? problem.status : error.status;
    const fieldErrors = extractFieldErrors(problem.errors);
    const title = problem.title?.trim() || defaultTitleForStatus(status);
    const detail =
      problem.detail?.trim() ||
      firstValidationMessage(fieldErrors) ||
      title ||
      'An unexpected error occurred.';

    return new ApiError({
      status,
      title,
      detail,
      errorCode: typeof problem.errorCode === 'string' ? problem.errorCode : undefined,
      fieldErrors,
    });
  }

  const fallbackDetail =
    typeof error.error === 'string' && error.error.trim().length > 0
      ? error.error.trim()
      : error.message || `Request failed with status ${error.status}.`;

  return new ApiError({
    status: error.status,
    title: defaultTitleForStatus(error.status),
    detail: fallbackDetail,
  });
}

function defaultTitleForStatus(status: number): string {
  switch (status) {
    case 400:
      return 'Validation Error';
    case 404:
      return 'Resource Not Found';
    case 409:
      return 'Conflict';
    default:
      return status >= 500 ? 'Server Error' : 'Request Error';
  }
}
