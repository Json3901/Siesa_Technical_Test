import { createContext, useContext } from 'react'
import type { AppDependencies } from './container'

export const DependenciesContext = createContext<AppDependencies | null>(null)

/** Gives presentation code access to the use cases, without knowing how they are built. */
export function useDependencies(): AppDependencies {
  const dependencies = useContext(DependenciesContext)
  if (!dependencies) {
    throw new Error('useDependencies must be used inside <DependenciesProvider>.')
  }
  return dependencies
}
