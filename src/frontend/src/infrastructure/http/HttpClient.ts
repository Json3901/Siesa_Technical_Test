import { ApiError } from '../../application/errors/ApiError'

interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
  errors?: Record<string, string[]>
}

export type FetchFn = typeof fetch

/**
 * Thin typed wrapper over fetch. Translates non-success responses (RFC 9457 ProblemDetails)
 * into {@link ApiError}, so no other layer needs to know about HTTP.
 */
export class HttpClient {
  private readonly baseUrl: string
  private readonly fetchFn: FetchFn

  constructor(baseUrl = '', fetchFn: FetchFn = (input, init) => fetch(input, init)) {
    this.baseUrl = baseUrl
    this.fetchFn = fetchFn
  }

  get<T>(path: string): Promise<T> {
    return this.request<T>('GET', path)
  }

  getText(path: string): Promise<string> {
    return this.send('GET', path).then((response) => response.text())
  }

  post<T>(path: string, body?: unknown): Promise<T> {
    return this.request<T>('POST', path, body)
  }

  put<T>(path: string, body?: unknown): Promise<T> {
    return this.request<T>('PUT', path, body)
  }

  patch<T>(path: string, body?: unknown): Promise<T> {
    return this.request<T>('PATCH', path, body)
  }

  private async request<T>(method: string, path: string, body?: unknown): Promise<T> {
    const response = await this.send(method, path, body)
    if (response.status === 204) {
      return undefined as T
    }
    return (await response.json()) as T
  }

  private async send(method: string, path: string, body?: unknown): Promise<Response> {
    const response = await this.fetchFn(`${this.baseUrl}${path}`, {
      method,
      headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
    })

    if (!response.ok) {
      throw await toApiError(response)
    }
    return response
  }
}

async function toApiError(response: Response): Promise<ApiError> {
  let problem: ProblemDetails = {}
  try {
    problem = (await response.json()) as ProblemDetails
  } catch {
    // The body is not JSON (e.g. a proxy error page): fall back to the HTTP status text.
  }
  return new ApiError(
    response.status,
    problem.title ?? (response.statusText || 'Request failed'),
    problem.detail,
    problem.errors ?? {},
  )
}
