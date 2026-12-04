export type StatusFilterValue = 'all' | 'active' | 'inactive'

/** Maps the select value to the `isActive` query parameter. */
export const toIsActive = (value: StatusFilterValue): boolean | undefined =>
  value === 'all' ? undefined : value === 'active'
