import type { PartnerGateway } from '../../application/ports/PartnerGateway'
import type { Partner, PartnerFilter, PartnerInput, PartnerKind } from '../../domain/catalog/Partner'
import type { HttpClient } from '../http/HttpClient'
import { toQueryString } from '../http/query'

/** Adapter over `/api/suppliers` or `/api/customers` (HU-02). Blank optional fields are sent as null. */
export class HttpPartnerGateway implements PartnerGateway {
  private readonly http: HttpClient
  private readonly basePath: string

  constructor(http: HttpClient, kind: PartnerKind) {
    this.http = http
    this.basePath = `/api/${kind}`
  }

  list(filter: PartnerFilter): Promise<Partner[]> {
    return this.http.get(`${this.basePath}${toQueryString({ search: filter.search, isActive: filter.isActive })}`)
  }

  get(id: number): Promise<Partner> {
    return this.http.get(`${this.basePath}/${id}`)
  }

  create(input: PartnerInput): Promise<Partner> {
    return this.http.post(this.basePath, toBody(input))
  }

  update(id: number, input: PartnerInput): Promise<Partner> {
    return this.http.put(`${this.basePath}/${id}`, toBody(input))
  }

  setStatus(id: number, isActive: boolean): Promise<void> {
    return this.http.patch(`${this.basePath}/${id}/status`, { isActive })
  }
}

const toBody = (input: PartnerInput) => ({
  name: input.name,
  taxId: input.taxId || null,
  email: input.email || null,
  phone: input.phone || null,
})
