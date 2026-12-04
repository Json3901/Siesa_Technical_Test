import { ApiError } from '../../application/errors/ApiError'

/** Field errors of a failed request, or an empty object. */
export const fieldErrorsOf = (error: unknown): Readonly<Record<string, string[]>> =>
  error instanceof ApiError ? error.fieldErrors : {}
