import { describe, expect, it } from 'vitest'
import { toImageDataUrl } from './imageData'

describe('toImageDataUrl', () => {
  it('builds a data URL for a PNG or JPEG sent as base64', () => {
    expect(toImageDataUrl('iVBORw0KGgo=', 'image/png')).toBe('data:image/png;base64,iVBORw0KGgo=')
    expect(toImageDataUrl('/9j/4AAQ', 'image/jpeg')).toBe('data:image/jpeg;base64,/9j/4AAQ')
  })

  it('gives undefined without an image or a type', () => {
    expect(toImageDataUrl(null, 'image/png')).toBeUndefined()
    expect(toImageDataUrl(undefined, 'image/png')).toBeUndefined()
    expect(toImageDataUrl('', 'image/png')).toBeUndefined()
    expect(toImageDataUrl('iVBORw0KGgo=', null)).toBeUndefined()
  })

  it('refuses a type that is not an image and text that is not base64', () => {
    expect(toImageDataUrl('iVBORw0KGgo=', 'text/html')).toBeUndefined()
    expect(toImageDataUrl('not base64!', 'image/png')).toBeUndefined()
    expect(toImageDataUrl('abc', 'image/png')).toBeUndefined()
  })
})
