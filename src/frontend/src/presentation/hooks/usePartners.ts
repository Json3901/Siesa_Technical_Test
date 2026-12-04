import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { PartnerFilter, PartnerInput, PartnerKind } from '../../domain/catalog/Partner'
import { useDependencies } from '../../di/dependenciesContext'

export function usePartners(kind: PartnerKind, filter: PartnerFilter = {}) {
  const { partners } = useDependencies()
  return useQuery({ queryKey: [kind, 'list', filter], queryFn: () => partners[kind].list(filter) })
}

/** Create, update and activate/deactivate. Every success refreshes the lists of that kind. */
export function usePartnerMutations(kind: PartnerKind) {
  const { partners } = useDependencies()
  const queryClient = useQueryClient()
  const onSuccess = () => queryClient.invalidateQueries({ queryKey: [kind] })

  return {
    create: useMutation({ mutationFn: (input: PartnerInput) => partners[kind].create(input), onSuccess }),
    update: useMutation({
      mutationFn: ({ id, input }: { id: number; input: PartnerInput }) => partners[kind].update(id, input),
      onSuccess,
    }),
    setStatus: useMutation({
      mutationFn: ({ id, isActive }: { id: number; isActive: boolean }) => partners[kind].setStatus(id, isActive),
      onSuccess,
    }),
  }
}
