import { HttpResponse, http } from 'msw'
import { server } from '../../test/server'
import { HttpClient } from '../http/HttpClient'
import { HttpPartnerGateway } from './HttpPartnerGateway'

describe('HttpPartnerGateway', () => {
  it.each(['suppliers', 'customers'] as const)('maps every operation to /api/%s and sends blanks as null', async (kind) => {
    const calls: string[] = []
    server.use(
      http.all(`*/api/${kind}*`, async ({ request }) => {
        const url = new URL(request.url)
        const body = request.method === 'GET' ? '' : JSON.stringify(await request.json())
        calls.push(`${request.method} ${url.pathname}${url.search} ${body}`.trim())
        if (request.method === 'PATCH') return new HttpResponse(null, { status: 204 })
        return HttpResponse.json(request.method === 'GET' && url.pathname.endsWith(kind) ? [] : { id: 1 })
      }),
    )
    const gateway = new HttpPartnerGateway(new HttpClient('http://localhost'), kind)
    const input = { name: 'A', taxId: '', email: 'a@b.co', phone: '' }

    await gateway.list({ search: 'a', isActive: true })
    await gateway.get(2)
    await gateway.create(input)
    await gateway.update(2, input)
    await gateway.setStatus(2, false)

    expect(calls).toEqual([
      `GET /api/${kind}?search=a&isActive=true`,
      `GET /api/${kind}/2`,
      `POST /api/${kind} {"name":"A","taxId":null,"email":"a@b.co","phone":null}`,
      `PUT /api/${kind}/2 {"name":"A","taxId":null,"email":"a@b.co","phone":null}`,
      `PATCH /api/${kind}/2/status {"isActive":false}`,
    ])
  })
})
