/** Lifecycle shared by purchases and sales (RN-07). */
export type DocumentStatus = 'Confirmed' | 'Cancelled'

/** Line being edited in a purchase or sale form. Numbers stay as text until submitted. */
export interface DraftLine {
  key: number
  productId: number | null
  quantity: string
  unitCost: string
}

let nextLineKey = 1

/** Empty line with a unique key for React lists. */
export const newDraftLine = (): DraftLine => ({ key: nextLineKey++, productId: null, quantity: '1', unitCost: '' })

/** Rounds half away from zero to 2 decimals, like the backend (design.md §4.8). */
export const roundAmount = (value: number): number => Math.sign(value) * Math.round((Math.abs(value) + Number.EPSILON) * 100) / 100

export const lineTotal = (quantity: number, unitValue: number): number =>
  Number.isFinite(quantity) && Number.isFinite(unitValue) ? roundAmount(quantity * unitValue) : 0

export const documentTotal = (lines: { quantity: number; unitValue: number }[]): number =>
  roundAmount(lines.reduce((total, line) => total + lineTotal(line.quantity, line.unitValue), 0))

/** Products that appear in more than one line (HU-06.3, HU-08). */
export const repeatedProducts = (productIds: (number | null)[]): number[] => {
  const seen = new Set<number>()
  const repeated = new Set<number>()
  for (const id of productIds) {
    if (id === null) continue
    if (seen.has(id)) repeated.add(id)
    seen.add(id)
  }
  return [...repeated]
}
