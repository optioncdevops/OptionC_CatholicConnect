import { describe, expect, it } from 'vitest'
import { isoTimePart, joinDateTime, monthEndIsoDate, monthName, monthStartIsoDate, shiftIsoDate, toApiTime, toInputDateTime, toInputTime } from './dateFormat'

describe('shiftIsoDate, monthStartIsoDate and monthEndIsoDate', () => {
  it('moves a date by months, then days, clamping to the end of a shorter month', () => {
    expect(shiftIsoDate('2026-11-15', -6)).toBe('2026-05-15')
    expect(shiftIsoDate('2026-01-31', 1)).toBe('2026-02-28')
    expect(shiftIsoDate('2026-12-31', 0, 1)).toBe('2027-01-01')
    expect(shiftIsoDate('2026-11-15T09:30:00Z', 0, -15)).toBe('2026-10-31')
  })

  it('gives the first and the last day of the month', () => {
    expect(monthStartIsoDate('2026-11-15')).toBe('2026-11-01')
    expect(monthEndIsoDate('2026-11-15')).toBe('2026-11-30')
    expect(monthEndIsoDate('2028-02-03')).toBe('2028-02-29')
  })

  it('gives an empty text without a real date', () => {
    expect(shiftIsoDate('', 1)).toBe('')
    expect(shiftIsoDate('2026-02-30', 1)).toBe('')
    expect(monthStartIsoDate(null)).toBe('')
    expect(monthEndIsoDate(undefined)).toBe('')
  })
})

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

describe('toInputTime and toApiTime', () => {
  it('keeps the hours and minutes of an API time and gives the API time of an input', () => {
    expect(toInputTime('07:30:00')).toBe('07:30')
    expect(toInputTime(' 23:05 ')).toBe('23:05')
    expect(toApiTime('07:30')).toBe('07:30:00')
    expect(toApiTime('09:15:45')).toBe('09:15:00')
  })

  it('gives an empty text without a valid time', () => {
    expect(toInputTime(null)).toBe('')
    expect(toInputTime('')).toBe('')
    expect(toInputTime('24:00')).toBe('')
    expect(toInputTime('7:30')).toBe('')
    expect(toApiTime(undefined)).toBe('')
  })
})

describe('monthName', () => {
  it('names the months long and short', () => {
    expect(monthName(1)).toBe('January')
    expect(monthName(12)).toBe('December')
    expect(monthName(9, 'short')).toBe('Sep')
  })

  it('gives an empty text for a number that is not a month', () => {
    expect(monthName(0)).toBe('')
    expect(monthName(13)).toBe('')
    expect(monthName(2.5)).toBe('')
  })
})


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
