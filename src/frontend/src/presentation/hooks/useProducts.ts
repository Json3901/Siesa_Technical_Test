import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ProductFilter, ProductInput, ProductUpdate } from '../../domain/catalog/Product'
import { useDependencies } from '../../di/dependenciesContext'

export const productKeys = {
  all: ['products'] as const,
  list: (filter: ProductFilter) => ['products', 'list', filter] as const,
}

export function useProducts(filter: ProductFilter = {}) {
  const { products } = useDependencies()
  return useQuery({ queryKey: productKeys.list(filter), queryFn: () => products.list(filter) })
}

/** Create, update and activate/deactivate. Every success refreshes the product lists. */
export function useProductMutations() {
  const { products } = useDependencies()
  const queryClient = useQueryClient()
  const onSuccess = () => queryClient.invalidateQueries({ queryKey: productKeys.all })

  return {
    create: useMutation({ mutationFn: (input: ProductInput) => products.create(input), onSuccess }),
    update: useMutation({
      mutationFn: ({ id, input }: { id: number; input: ProductUpdate }) => products.update(id, input),
      onSuccess,
    }),
    setStatus: useMutation({
      mutationFn: ({ id, isActive }: { id: number; isActive: boolean }) => products.setStatus(id, isActive),
      onSuccess,
    }),
  }
}
