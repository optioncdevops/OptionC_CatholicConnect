import { describe, expect, it } from 'vitest'
import { formatPhoneDisplay, formatPhoneMask, toPhoneDigits } from './phoneFormat'

describe('toPhoneDigits', () => {
  it('keeps only the digits, at most ten', () => {
    expect(toPhoneDigits('(555) 123-4567')).toBe('5551234567')
    expect(toPhoneDigits('555.123.4567 ext 89')).toBe('5551234567')
  })

  it('gives an empty text for nothing', () => {
    expect(toPhoneDigits(null)).toBe('')
    expect(toPhoneDigits(undefined)).toBe('')
    expect(toPhoneDigits('   ')).toBe('')
    expect(toPhoneDigits('abc')).toBe('')
  })
})

describe('formatPhoneMask', () => {
  it('grows the mask while digits are typed', () => {
    expect(formatPhoneMask('5')).toBe('(5')
    expect(formatPhoneMask('555')).toBe('(555')
    expect(formatPhoneMask('5551')).toBe('(555) 1')
    expect(formatPhoneMask('555123')).toBe('(555) 123')
    expect(formatPhoneMask('5551234')).toBe('(555) 123-4')
    expect(formatPhoneMask('5551234567')).toBe('(555) 123-4567')
  })

  it('formats a masked or longer text from its first ten digits', () => {
    expect(formatPhoneMask('(555) 123-4567')).toBe('(555) 123-4567')
    expect(formatPhoneMask('555123456789')).toBe('(555) 123-4567')
  })

  it('gives an empty text when there are no digits', () => {
    expect(formatPhoneMask(null)).toBe('')
    expect(formatPhoneMask(undefined)).toBe('')
    expect(formatPhoneMask('(')).toBe('')
  })
})

describe('formatPhoneDisplay', () => {
  it('masks a number of exactly ten digits', () => {
    expect(formatPhoneDisplay('5551234567')).toBe('(555) 123-4567')
    expect(formatPhoneDisplay(' 5551234567 ')).toBe('(555) 123-4567')
  })

  it('keeps any other text as it is', () => {
    expect(formatPhoneDisplay('12345')).toBe('12345')
    expect(formatPhoneDisplay('555123456789')).toBe('555123456789')
    expect(formatPhoneDisplay('(555) 123-4567')).toBe('(555) 123-4567')
  })

  it('gives an empty text for nothing', () => {
    expect(formatPhoneDisplay(null)).toBe('')
    expect(formatPhoneDisplay(undefined)).toBe('')
    expect(formatPhoneDisplay('  ')).toBe('')
  })
})
