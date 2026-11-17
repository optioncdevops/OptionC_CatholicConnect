import { describe, expect, it } from 'vitest'
import { formatCurrency } from './format'
import { formatMoney } from './money'

describe('formatMoney', () => {
  it('shows dollars with thousands separators and two decimals', () => {
    expect(formatMoney(1234.5)).toBe('$1,234.50')
    expect(formatMoney(99_999_999.99)).toBe('$99,999,999.99')
    expect(formatMoney(1)).toBe('$1.00')
    expect(formatMoney(0)).toBe('$0.00')
  })

  it('rounds to the cent and keeps the sign', () => {
    expect(formatMoney(10.005)).toBe('$10.01')
    expect(formatMoney(-3)).toBe('-$3.00')
  })

  it('gives a dash for no amount', () => {
    expect(formatMoney(null)).toBe('-')
    expect(formatMoney(undefined)).toBe('-')
    expect(formatMoney(Number.NaN)).toBe('-')
    expect(formatMoney(Number.POSITIVE_INFINITY)).toBe('-')
  })

  it('leaves formatCurrency in whole dollars', () => {
    expect(formatCurrency(1234.5)).toBe('$1,235')
  })
})
