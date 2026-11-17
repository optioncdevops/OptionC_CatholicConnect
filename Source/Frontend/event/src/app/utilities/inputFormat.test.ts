import { describe, expect, it } from 'vitest'
import { applyInputFormat, digitsOnly, formatUsPhone, formatUsZip } from './inputFormat'

describe('digitsOnly', () => {
  it('keeps the digits in order and handles blank input', () => {
    expect(digitsOnly('(555) 123-4567 ext')).toBe('5551234567')
    expect(digitsOnly(null)).toBe('')
    expect(digitsOnly(undefined)).toBe('')
  })
})

describe('formatUsPhone', () => {
  it('shapes the number while it is typed', () => {
    expect(formatUsPhone('5')).toBe('(5')
    expect(formatUsPhone('555')).toBe('(555')
    expect(formatUsPhone('5551')).toBe('(555) 1')
    expect(formatUsPhone('5551234')).toBe('(555) 123-4')
    expect(formatUsPhone('5551234567')).toBe('(555) 123-4567')
  })

  it('drops letters and keeps only ten digits', () => {
    expect(formatUsPhone('abc')).toBe('')
    expect(formatUsPhone('555123456789')).toBe('(555) 123-4567')
  })
})

describe('formatUsZip', () => {
  it('shows five digits, then a hyphen and four more', () => {
    expect(formatUsZip('12345')).toBe('12345')
    expect(formatUsZip('123456')).toBe('12345-6')
    expect(formatUsZip('1234567890')).toBe('12345-6789')
  })
})

describe('applyInputFormat', () => {
  it('picks the format by name', () => {
    expect(applyInputFormat('phone', '5551234567')).toBe('(555) 123-4567')
    expect(applyInputFormat('zip', '123456789')).toBe('12345-6789')
    expect(applyInputFormat('digits', 'a1b2')).toBe('12')
  })
})
