/** One formatter per fraction-digit pair, made once and reused (a table cell calls these many times). */
const formatters = new Map<string, Intl.NumberFormat>()

const formatterFor = (minimumFractionDigits: number, maximumFractionDigits: number, signed: boolean): Intl.NumberFormat => {
  const key = `${String(minimumFractionDigits)}:${String(maximumFractionDigits)}:${String(signed)}`
  let formatter = formatters.get(key)
  if (!formatter) {
    formatter = new Intl.NumberFormat('en-US', { minimumFractionDigits, maximumFractionDigits, signDisplay: signed ? 'exceptZero' : 'auto' })
    formatters.set(key, formatter)
  }
  return formatter
}

/** A whole number grouped by thousands (`1234567` becomes `1,234,567`): a token count, a balance; `-` when the value is `null`, `undefined` or not a number. */
export const formatInteger = (value: number | null | undefined): string =>
  typeof value === 'number' && Number.isFinite(value) ? formatterFor(0, 0, false).format(value) : '-'

/** A whole number with its sign shown (`1500` becomes `+1,500`, `-200` stays `-200`, zero stays `0`): a ledger movement; `-` when the value is `null`, `undefined` or not a number. */
export const formatSignedInteger = (value: number | null | undefined): string =>
  typeof value === 'number' && Number.isFinite(value) ? formatterFor(0, 0, true).format(value) : '-'

/** A number grouped by thousands with at least `minimumFractionDigits` and at most `maximumFractionDigits` decimals (`0.5` with 0 and 4 becomes `0.5`); `-` when the value is `null`, `undefined` or not a number. */
export const formatDecimal = (value: number | null | undefined, minimumFractionDigits: number, maximumFractionDigits: number): string =>
  typeof value === 'number' && Number.isFinite(value) ? formatterFor(minimumFractionDigits, maximumFractionDigits, false).format(value) : '-'

/** A US dollar amount with a `$`, at least `minimumFractionDigits` and at most `maximumFractionDigits` decimals (`0.0042` with 2 and 6 becomes `$0.0042`); `-` when the value is `null`, `undefined` or not a number. */
export const formatUsd = (value: number | null | undefined, minimumFractionDigits: number, maximumFractionDigits: number): string =>
  typeof value === 'number' && Number.isFinite(value) ? `$${formatterFor(minimumFractionDigits, maximumFractionDigits, false).format(value)}` : '-'

/** A ratio from 0 to 1 as a percentage (`0.4567` becomes `45.7%`, `1` becomes `100%`) with at most `maximumFractionDigits` decimals (1 by default); `-` when the value is `null`, `undefined`, blank or not a number. */
export const formatPercent = (ratio: number | string | null | undefined, maximumFractionDigits = 1): string => {
  const value = typeof ratio === 'string' ? (ratio.trim() === '' ? Number.NaN : Number(ratio)) : ratio
  return typeof value === 'number' && Number.isFinite(value) ? `${formatterFor(0, maximumFractionDigits, false).format(value * 100)}%` : '-'
}
