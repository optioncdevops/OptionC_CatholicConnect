const money = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', minimumFractionDigits: 2, maximumFractionDigits: 2 })

/**
 * An amount of money in US dollars with its cents (`1234.5` becomes `'$1,234.50'`, `0` becomes `'$0.00'`, `-3` becomes `'-$3.00'`); `'-'` when
 * there is no amount (`null`, `undefined`, `NaN`, an infinity). The donation screens use it; `formatCurrency` of `format.ts` stays whole dollars.
 */
export const formatMoney = (value: number | null | undefined): string =>
  typeof value === 'number' && Number.isFinite(value) ? money.format(value) : '-'
