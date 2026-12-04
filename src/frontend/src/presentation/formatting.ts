const money = new Intl.NumberFormat('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
const cost = new Intl.NumberFormat('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 4 })
const dateTime = new Intl.DateTimeFormat('en-US', { dateStyle: 'medium', timeStyle: 'short' })

export const formatMoney = (value: number): string => money.format(value)

/** Average costs keep up to 4 decimals (RN-05). */
export const formatCost = (value: number): string => cost.format(value)

export const formatDateTime = (value: string): string => dateTime.format(new Date(value))
