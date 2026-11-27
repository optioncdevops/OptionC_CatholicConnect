const currency = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', maximumFractionDigits: 0 })
const amount = new Intl.NumberFormat('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
const compact = new Intl.NumberFormat('en-US', { notation: 'compact', maximumFractionDigits: 1 })

export const formatCurrency = (value: number): string => currency.format(value)
/** A money amount without a currency symbol, grouped, with two decimals (`1,250.00`): the currency is the diocese's, not the browser's. */
export const formatAmount = (value: number): string => amount.format(value)
export const formatCompact =(value: number): string => compact.format(value)
export const initialsOf = (name: string): string =>
  name.replace(/[^\p{L}\p{N}\s]/gu, ' ').split(/\s+/).filter(Boolean).slice(0, 2).map((part) => part[0]?.toUpperCase() ?? '').join('')

/**
 * An amount of money to two decimals. With a currency code it is written as that currency (`$12.50`; an unknown code falls back to the amount and
 * the code); without one it is the plain amount (`12.50`). Unlike `formatCurrency` it never rounds to whole units, so a price keeps its cents.
 */
export const formatMoney = (amount: number, currencyCode?: string): string => {
  if (!currencyCode) return amount.toFixed(2)
  try {
    return new Intl.NumberFormat('en-US', { style: 'currency', currency: currencyCode }).format(amount)
  } catch {
    return `${amount.toFixed(2)} ${currencyCode}`
  }
}

/** An amount of money in whole units (`$26,000`), for a headline figure where the cents only make it longer; the currency code makes it that currency, an unknown code falls back to the amount and the code. */
export const formatMoneyWhole = (amount: number, currencyCode: string): string => {
  try {
    return new Intl.NumberFormat('en-US', { style: 'currency', currency: currencyCode, maximumFractionDigits: 0 }).format(amount)
  } catch {
    return `${Math.round(amount).toLocaleString('en-US')} ${currencyCode}`
  }
}
