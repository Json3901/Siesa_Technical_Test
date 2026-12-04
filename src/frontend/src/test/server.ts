import { HttpResponse, http } from 'msw'
import { setupServer } from 'msw/node'

/** Default API mocks for tests. Individual tests override them with server.use(...). */
export const handlers = [http.get('*/api/health', () => HttpResponse.text('Healthy'))]

export const server = setupServer(...handlers)
