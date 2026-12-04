import { isOperational, type SystemHealth } from '../../../domain/health/SystemHealth'
import type { HealthGateway } from '../../ports/HealthGateway'
import { makeGetSystemHealth } from './getSystemHealth'

describe('getSystemHealth use case', () => {
  it('returns the health provided by the port (no HTTP involved)', async () => {
    const health: SystemHealth = { status: 'Degraded', checkedAt: new Date() }
    const fakeGateway: HealthGateway = { getHealth: vi.fn().mockResolvedValue(health) }

    await expect(makeGetSystemHealth(fakeGateway)()).resolves.toBe(health)
    expect(fakeGateway.getHealth).toHaveBeenCalledOnce()
  })
})

describe('isOperational', () => {
  it.each([
    ['Healthy', true],
    ['Degraded', false],
    ['Unhealthy', false],
  ] as const)('%s → %s', (status, expected) => {
    expect(isOperational({ status, checkedAt: new Date() })).toBe(expected)
  })
})
