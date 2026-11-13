import { describe, expect, it } from 'vitest'
import { buildMonthGrid, currentMonth, formatIsoDate } from './calendarDates'

describe('currentMonth', () => {
  it('is the first day of the month of the given day', () => {
    expect(formatIsoDate(currentMonth(new Date(2026, 10, 12)))).toBe('2026-11-01')
    expect(formatIsoDate(currentMonth(new Date(2026, 11, 31)))).toBe('2026-12-01')
  })

  it('opens a month grid that holds the given day', () => {
    const days = buildMonthGrid(currentMonth(new Date(2026, 1, 28))).flat()
    expect(days.some((day) => day.iso === '2026-02-28' && day.inMonth)).toBe(true)
  })
})
