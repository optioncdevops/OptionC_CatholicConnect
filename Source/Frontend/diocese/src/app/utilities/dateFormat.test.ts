import { describe, expect, it } from 'vitest'
import { isoTimePart, joinDateTime } from './dateFormat'

describe('isoTimePart', () => {
  it('takes the hour and minute from the text of an API date-time', () => {
    expect(isoTimePart('2026-11-10T09:30:00')).toBe('09:30')
    expect(isoTimePart('2026-11-10T23:05:00Z')).toBe('23:05')
  })

  it('answers an empty text when there is no time', () => {
    expect(isoTimePart('2026-11-10')).toBe('')
    expect(isoTimePart('')).toBe('')
    expect(isoTimePart(null)).toBe('')
    expect(isoTimePart(undefined)).toBe('')
  })

  it('gives an empty text without a real date', () => {
    expect(shiftIsoDate('', 1)).toBe('')
    expect(shiftIsoDate('2026-02-30', 1)).toBe('')
    expect(monthStartIsoDate(null)).toBe('')
    expect(monthEndIsoDate(undefined)).toBe('')
  })
})

describe('joinDateTime', () => {
  it('joins a date and a time as an API date-time', () => {
    expect(joinDateTime('2026-11-10', '09:30')).toBe('2026-11-10T09:30:00')
  })

  it('answers an empty text when either part is empty or not in its form', () => {
    expect(joinDateTime('', '09:30')).toBe('')
    expect(joinDateTime('2026-11-10', '')).toBe('')
    expect(joinDateTime('2026-11-10', '9:30')).toBe('')
    expect(joinDateTime('not a date', '09:30')).toBe('')
  })
})
