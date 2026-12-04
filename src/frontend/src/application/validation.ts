import { ApiError } from './errors/ApiError'

/** Field errors keyed by the backend property name (PascalCase, as in ValidationProblemDetails). */
export type FieldErrors = Record<string, string[]>

/** Small fluent builder used by the use cases to mirror the backend validators on the client. */
export class ValidationErrors {
  private readonly errors: FieldErrors = {}

  require(field: string, value: string, label: string): this {
    if (value.trim() === '') this.add(field, `${label} is required.`)
    return this
  }

  maxLength(field: string, value: string, max: number, label: string): this {
    if (value.trim().length > max) this.add(field, `${label} must be ${max} characters or fewer.`)
    return this
  }

  nonNegative(field: string, value: number, label: string): this {
    if (!Number.isFinite(value) || value < 0) this.add(field, `${label} must be greater than or equal to 0.`)
    return this
  }

  positiveInteger(field: string, value: number, label: string): this {
    if (!Number.isInteger(value) || value <= 0) this.add(field, `${label} must be a whole number greater than 0.`)
    return this
  }

  nonNegativeInteger(field: string, value: number, label: string): this {
    if (!Number.isInteger(value) || value < 0) this.add(field, `${label} must be a whole number greater than or equal to 0.`)
    return this
  }

  add(field: string, message: string): this {
    this.errors[field] = [...(this.errors[field] ?? []), message]
    return this
  }

  get result(): FieldErrors {
    return this.errors
  }
}

/** Throws a 400 {@link ApiError} with the field errors, so the UI handles client and server validation alike. */
export function rejectIfInvalid(errors: FieldErrors): void {
  if (Object.keys(errors).length > 0) {
    throw new ApiError(400, 'Validation failed', 'Please correct the highlighted fields.', errors)
  }
}
