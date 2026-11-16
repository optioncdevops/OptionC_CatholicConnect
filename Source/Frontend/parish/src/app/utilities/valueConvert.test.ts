import { describe, expect, it } from 'vitest'
import { emptyToUndefined, idToText, intToText, shortenText, toNumberOrUndefined, toPositiveInt } from './valueConvert'

describe('shortenText', () => {
  it('keeps a short text, collapsing its white space', () => {
    expect(shortenText('  Visited\n the   family. ', 40)).toBe('Visited the family.')
    expect(shortenText('abcde', 5)).toBe('abcde')
  })

  it('cuts a long text at the last space before the limit and marks the cut', () => {
    expect(shortenText('The family asked for a home visit next week', 20)).toBe('The family asked for…')
    expect(shortenText('Supercalifragilistic', 5)).toBe('Super…')
  })

  it('gives an empty text for nothing', () => {
    expect(shortenText(null, 10)).toBe('')
    expect(shortenText(undefined, 10)).toBe('')
    expect(shortenText('   ', 10)).toBe('')
  })
})

describe('valueConvert', () => {
  it('turns a positive whole number text into a number and anything else into undefined', () => {
    expect(toPositiveInt('12')).toBe(12)
    expect(toPositiveInt(' 7 ')).toBe(7)
    expect(toPositiveInt('0')).toBeUndefined()
    expect(toPositiveInt('-3')).toBeUndefined()
    expect(toPositiveInt('1.5')).toBeUndefined()
    expect(toPositiveInt(null)).toBeUndefined()
  })

  it('writes a positive id as text and leaves zero, negatives and missing values empty', () => {
    expect(idToText(12)).toBe('12')
    expect(idToText(0)).toBe('')
    expect(idToText(-1)).toBe('')
    expect(idToText(null)).toBe('')
  })

  it('writes any whole number as text, negative codes included', () => {
    expect(intToText(-1)).toBe('-1')
    expect(intToText(0)).toBe('0')
    expect(intToText(7)).toBe('7')
    expect(intToText(1.5)).toBe('')
    expect(intToText(null)).toBe('')
    expect(intToText(undefined)).toBe('')
  })

  it('reads a number from text, negatives included', () => {
    expect(toNumberOrUndefined('-6')).toBe(-6)
    expect(toNumberOrUndefined('3.5')).toBe(3.5)
    expect(toNumberOrUndefined(' ')).toBeUndefined()
    expect(toNumberOrUndefined('x')).toBeUndefined()
  })

  it('turns blank text into undefined', () => {
    expect(emptyToUndefined('  a ')).toBe('a')
    expect(emptyToUndefined('   ')).toBeUndefined()
    expect(emptyToUndefined(null)).toBeUndefined()
  })
})