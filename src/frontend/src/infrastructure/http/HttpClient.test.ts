import { HttpResponse, http } from 'msw'
import { ApiError } from '../../application/errors/ApiError'
import { server } from '../../test/server'
import { HttpClient } from './HttpClient'

const client = new HttpClient('http://localhost')

describe('HttpClient', () => {
  it('sends JSON bodies and parses JSON responses for every verb', async () => {
    const received: unknown[] = []
    server.use(
      http.get('http://localhost/api/items', () => HttpResponse.json([{ id: 1 }])),
      http.post('http://localhost/api/items', async ({ request }) => {
        received.push(await request.json())
        return HttpResponse.json({ id: 2 }, { status: 201 })
      }),
      http.put('http://localhost/api/items/2', () => HttpResponse.json({ id: 2, name: 'Updated' })),
      http.patch('http://localhost/api/items/2/status', () => new HttpResponse(null, { status: 204 })),
    )

    await expect(client.get('/api/items')).resolves.toEqual([{ id: 1 }])
    await expect(client.post('/api/items', { name: 'New' })).resolves.toEqual({ id: 2 })
    await expect(client.put('/api/items/2', { name: 'Updated' })).resolves.toEqual({ id: 2, name: 'Updated' })
    await expect(client.patch('/api/items/2/status', { isActive: false })).resolves.toBeUndefined()
    expect(received).toEqual([{ name: 'New' }])
  })

  it('translates ProblemDetails into an ApiError with field errors', async () => {
    server.use(
      http.post('http://localhost/api/items', () =>
        HttpResponse.json(
          { title: 'Validation failed', detail: 'One or more validation errors occurred.', status: 400, errors: { sku: ['SKU is required.'] } },
          { status: 400 },
        ),
      ),
    )

    const error = await client.post('/api/items', {}).catch((e: unknown) => e)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 400, title: 'Validation failed', message: 'One or more validation errors occurred.' })
    expect((error as ApiError).fieldErrors).toEqual({ sku: ['SKU is required.'] })
    expect((error as ApiError).isValidation).toBe(true)
  })

  it('falls back to the status text when the error body is not JSON', async () => {
    server.use(http.get('http://localhost/api/items', () => new HttpResponse('<html>Bad gateway</html>', { status: 502, statusText: 'Bad Gateway' })))

    await expect(client.get('/api/items')).rejects.toMatchObject({ status: 502, title: 'Bad Gateway', message: 'Bad Gateway', fieldErrors: {} })
  })

  it('uses a generic title when there is neither ProblemDetails nor status text', async () => {
    // A fake fetch is injected because MSW fills in a default status text.
    const bareClient = new HttpClient('', async () => new Response(null, { status: 500, statusText: '' }))

    await expect(bareClient.get('/api/items')).rejects.toMatchObject({ status: 500, title: 'Request failed' })
  })

  it('uses the global fetch and an empty base URL by default', async () => {
    const defaultClient = new HttpClient()
    const fetchSpy = vi.spyOn(globalThis, 'fetch').mockResolvedValue(new Response('Healthy'))

    await expect(defaultClient.getText('/api/health')).resolves.toBe('Healthy')
    expect(fetchSpy).toHaveBeenCalledWith('/api/health', expect.objectContaining({ method: 'GET' }))
    fetchSpy.mockRestore()
  })
})

describe('ApiError', () => {
  it.each([
    [400, 'isValidation'],
    [404, 'isNotFound'],
    [409, 'isConflict'],
    [422, 'isBusinessRule'],
  ] as const)('flags status %i as %s', (status, flag) => {
    const error = new ApiError(status, 'Title')

    expect(error[flag]).toBe(true)
    expect(error.message).toBe('Title')
    expect(error.name).toBe('ApiError')
  })
})
