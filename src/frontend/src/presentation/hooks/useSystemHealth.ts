import { useQuery } from '@tanstack/react-query'
import { useDependencies } from '../../di/dependenciesContext'

/** Presentation adapter: exposes the getSystemHealth use case through TanStack Query (cache + refetch). */
export function useSystemHealth() {
  const { getSystemHealth } = useDependencies()
  return useQuery({
    queryKey: ['system-health'],
    queryFn: () => getSystemHealth(),
    refetchInterval: 30_000,
  })
}
