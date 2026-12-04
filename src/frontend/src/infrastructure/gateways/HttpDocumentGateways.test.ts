import { HttpResponse, http } from 'msw'
import { server } from '../../test/server'
import { HttpClient } from '../http/HttpClient'
import { HttpPurchaseGateway } from './HttpPurchaseGateway'
import { HttpSaleGateway } from './HttpSaleGateway'

describe('document gateways', () => {
  it('map create and get to the purchases and sales endpoints', async () => {
    const calls: string[] = []
    server.use(
      http.all(/\/api\/(purchases|sales)/, async ({ request }) => {
        const url = new URL(request.url)
        const body = request.method === 'GET' ? '' : JSON.stringify(await request.json())
        calls.push(`${request.method} ${url.pathname}${url.search} ${body}`.trim())
        return HttpResponse.json({ id: 1 })
      }),
    )
    const client = new HttpClient('http://localhost')
    const purchases = new HttpPurchaseGateway(client)
    const sales = new HttpSaleGateway(client)

    await purchases.create({ supplierId: 1, lines: [] })
    await purchases.get(2)
    await sales.create({ customerId: 3, lines: [{ productId: 4, quantity: 5 }] })
    await sales.get(6)
    await purchases.list({ supplierId: 7, status: 'Confirmed' })
    await sales.list({})
    await purchases.cancel(2, 'a')
    await sales.cancel(6, 'b')

    expect(calls).toEqual([
      'POST /api/purchases {"supplierId":1,"lines":[]}',
      'GET /api/purchases/2',
      'POST /api/sales {"customerId":3,"lines":[{"productId":4,"quantity":5}]}',
      'GET /api/sales/6',
      'GET /api/purchases?supplierId=7&status=Confirmed',
      'GET /api/sales',
      'POST /api/purchases/2/cancel {"reason":"a"}',
      'POST /api/sales/6/cancel {"reason":"b"}',
    ])
  })
})
