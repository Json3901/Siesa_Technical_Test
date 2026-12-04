import { HttpResponse, http } from 'msw'
import { server } from '../../test/server'
import { HttpClient } from '../http/HttpClient'
import { HttpHealthGateway } from './HttpHealthGateway'

const checkedAt = new Date('2026-12-04T10:00:00Z')
const gateway = new HttpHealthGateway(new HttpClient('http://localhost'), () => checkedAt)

describe('HttpHealthGateway', () => {
  it('maps the health endpoint text to a SystemHealth', async () => {
    await expect(gateway.getHealth()).resolves.toEqual({ status: 'Healthy', checkedAt })
  })

  it('maps HTTP 503 to Unhealthy (database down)', async () => {
    server.use(http.get('http://localhost/api/health', () => HttpResponse.text('Unhealthy', { status: 503 })))

    await expect(gateway.getHealth()).resolves.toEqual({ status: 'Unhealthy', checkedAt })
  })

  it('treats an unknown body as Unhealthy', async () => {
    server.use(http.get('http://localhost/api/health', () => HttpResponse.text('???')))

    await expect(gateway.getHealth()).resolves.toMatchObject({ status: 'Unhealthy' })
  })

  it('rethrows other failures', async () => {
    server.use(http.get('http://localhost/api/health', () => new HttpResponse(null, { status: 500 })))

    await expect(gateway.getHealth()).rejects.toMatchObject({ status: 500 })
  })

  it('stamps the current time by default', async () => {
    const result = await new HttpHealthGateway(new HttpClient('http://localhost')).getHealth()

    expect(result.checkedAt).toBeInstanceOf(Date)
  })
})
