import type { Partner, PartnerFilter, PartnerInput } from '../../domain/catalog/Partner'

/** Port shared by suppliers and customers. */
export interface PartnerGateway {
  list(filter: PartnerFilter): Promise<Partner[]>
  get(id: number): Promise<Partner>
  create(input: PartnerInput): Promise<Partner>
  update(id: number, input: PartnerInput): Promise<Partner>
  setStatus(id: number, isActive: boolean): Promise<void>
}
