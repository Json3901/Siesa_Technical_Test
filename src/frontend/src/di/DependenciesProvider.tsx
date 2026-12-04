import type { ReactNode } from 'react'
import type { AppDependencies } from './container'
import { DependenciesContext } from './dependenciesContext'

export function DependenciesProvider({ dependencies, children }: { dependencies: AppDependencies; children: ReactNode }) {
  return <DependenciesContext.Provider value={dependencies}>{children}</DependenciesContext.Provider>
}
