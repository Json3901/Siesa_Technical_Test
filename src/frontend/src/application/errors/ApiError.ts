/**
 * Error raised by any gateway when the backend rejects a request.
 * Mirrors the backend ProblemDetails contract (design.md §3.3) without depending on HTTP details.
 */
export class ApiError extends Error {
  readonly status: number
  readonly title: string
  readonly fieldErrors: Readonly<Record<string, string[]>>

  constructor(status: number, title: string, detail?: string, fieldErrors: Record<string, string[]> = {}) {
    super(detail ?? title)
    this.name = 'ApiError'
    this.status = status
    this.title = title
    this.fieldErrors = fieldErrors
  }

  get isValidation(): boolean {
    return this.status === 400
  }

  get isNotFound(): boolean {
    return this.status === 404
  }

  get isConflict(): boolean {
    return this.status === 409
  }

  get isBusinessRule(): boolean {
    return this.status === 422
  }
}
