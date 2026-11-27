const currency = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', maximumFractionDigits: 0 })
const amount = new Intl.NumberFormat('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
const compact = new Intl.NumberFormat('en-US', { notation: 'compact', maximumFractionDigits: 1 })

export const formatCurrency = (value: number): string => currency.format(value)
/** A money amount without a currency symbol, grouped, with two decimals (`1,250.00`): the currency is the diocese's, not the browser's. */
export const formatAmount = (value: number): string => amount.format(value)
export const formatCompact =(value: number): string => compact.format(value)
export const initialsOf = (name: string): string =>
  name.replace(/[^\p{L}\p{N}\s]/gu, ' ').split(/\s+/).filter(Boolean).slice(0, 2).map((part) => part[0]?.toUpperCase() ?? '').join('')

const count = new Intl.NumberFormat('en-US', { maximumFractionDigits: 0 })
const percent = new Intl.NumberFormat('en-US', { maximumFractionDigits: 1 })

/** A whole count, grouped (`1234` becomes `'1,234'`); `'0'` when there is no number (`null`, `undefined`, `NaN`, an infinity). */
export const formatCount = (value: number | null | undefined): string => (typeof value === 'number' && Number.isFinite(value) ? count.format(value) : '0')

/** A percentage already scaled to 0-100, at most one decimal (`85.5` becomes `'85.5%'`, `90` becomes `'90%'`); `'0%'` when there is no number. */
export const formatPercent = (value: number | null | undefined): string => `${typeof value === 'number' && Number.isFinite(value) ? percent.format(value) : '0'}%`
