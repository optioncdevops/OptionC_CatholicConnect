import { describe, expect, it } from 'vitest'
import { isRichText, normalizeRichText, richTextToPlain } from './richText'

describe('richTextToPlain', () => {
  it('removes the tags and keeps a space between blocks and lines', () => {
    expect(richTextToPlain('<p>Mass at <strong>nine</strong>.</p><p>Bring<br>a friend</p>')).toBe('Mass at nine. Bring a friend')
  })

  it('decodes the common entities and collapses the white space', () => {
    expect(richTextToPlain('<p>Fish&nbsp;&amp;&nbsp;chips &lt;3 &quot;yes&quot; it&#39;s   fine</p>')).toBe('Fish & chips <3 "yes" it\'s fine')
  })

  it('gives an empty text for null, undefined, blank and empty markup', () => {
    expect(richTextToPlain(null)).toBe('')
    expect(richTextToPlain(undefined)).toBe('')
    expect(richTextToPlain('   ')).toBe('')
    expect(richTextToPlain('<p><br></p>')).toBe('')
  })
})

describe('normalizeRichText', () => {
  it('turns markup without text into an empty value', () => {
    expect(normalizeRichText('<p><br></p>')).toBe('')
    expect(normalizeRichText('<p>&nbsp;</p>')).toBe('')
    expect(normalizeRichText(null)).toBe('')
  })

  it('keeps markup with text, trimmed', () => {
    expect(normalizeRichText('  <p>Hello</p>\n')).toBe('<p>Hello</p>')
  })
})

describe('isRichText', () => {
  it('recognises HTML from the editor', () => {
    expect(isRichText('<p>Hello</p>')).toBe(true)
    expect(isRichText('Line one<br>Line two')).toBe(true)
  })

  it('treats plain text, comparisons and empty values as plain text', () => {
    expect(isRichText('Plain text\nwith a line break')).toBe(false)
    expect(isRichText('3 < 5 and 7 > 2')).toBe(false)
    expect(isRichText(null)).toBe(false)
    expect(isRichText('')).toBe(false)
  })
})
