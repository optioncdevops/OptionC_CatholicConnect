import { describe, expect, it } from 'vitest'
import { toInputDateTime } from './dateFormat'

describe('toInputDateTime', () => {
  it('keeps the date and the minutes of an API date-time as written', () => {
    expect(toInputDateTime('2026-11-13T09:30:00')).toBe('2026-11-13T09:30')
    expect(toInputDateTime(' 2024-09-01T18:05:59Z ')).toBe('2024-09-01T18:05')
  })

  it('gives an empty text without a date-time', () => {
    expect(toInputDateTime(null)).toBe('')
    expect(toInputDateTime(undefined)).toBe('')
    expect(toInputDateTime('')).toBe('')
    expect(toInputDateTime('2026-11-13')).toBe('')
    expect(toInputDateTime('13/11/2026 09:30')).toBe('')
  })
})