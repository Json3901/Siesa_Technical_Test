import { HttpResponse, http } from 'msw'
import { server } from '../../test/server'
import { HttpClient } from '../http/HttpClient'
import { toQueryString } from '../http/query'
import { HttpProductGateway } from './HttpProductGateway'

const gateway = new HttpProductGateway(new HttpClient('http://localhost'))

describe('HttpProductGateway', () => {
  it('maps every operation to the products endpoints', async () => {
    const calls: string[] = []
    server.use(
      http.all('*/api/products*', async ({ request }) => {
        const url = new URL(request.url)
        const body = request.method === 'GET' ? '' : JSON.stringify(await request.json())
        calls.push(`${request.method} ${url.pathname}${url.search} ${body}`.trim())
        if (request.method === 'PATCH') return new HttpResponse(null, { status: 204 })
        return HttpResponse.json(request.method === 'GET' && !url.pathname.match(/\d+$/) ? [] : { id: 1 })
      }),
    )

    await gateway.list({ search: 'lap', isActive: false })
    await gateway.list({})
    await gateway.get(1)
    await gateway.create({ sku: 'A', name: 'B', salePrice: 1, minStockThreshold: 0 })
    await gateway.update(1, { name: 'B', salePrice: 1, minStockThreshold: 0 })
    await gateway.setStatus(1, true)

    expect(calls).toEqual([
      'GET /api/products?search=lap&isActive=false',
      'GET /api/products',
      'GET /api/products/1',
      'POST /api/products {"sku":"A","name":"B","salePrice":1,"minStockThreshold":0}',
      'PUT /api/products/1 {"name":"B","salePrice":1,"minStockThreshold":0}',
      'PATCH /api/products/1/status {"isActive":true}',
    ])
  })
})

describe('toQueryString', () => {
  it('skips empty values and returns an empty string when nothing is left', () => {
    expect(toQueryString({ a: undefined, b: null, c: '' })).toBe('')
    expect(toQueryString({ a: 1, b: true, c: 'x y' })).toBe('?a=1&b=true&c=x+y')
  })
})
