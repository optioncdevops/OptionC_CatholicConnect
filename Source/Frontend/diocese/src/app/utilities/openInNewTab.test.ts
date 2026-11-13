import { afterEach, describe, expect, it, vi } from 'vitest'
import { openInNewTab } from './openInNewTab'

describe('openInNewTab', () => {
  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('opens an https address in a new tab with noopener and noreferrer, and removes its temporary link', () => {
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined)
    expect(openInNewTab('https://portal.example.test/auto-login?transferId=abc')).toBe(true)
    const clicked = click.mock.contexts[0] as HTMLAnchorElement | undefined
    expect(clicked?.target).toBe('_blank')
    expect(clicked?.rel).toBe('noopener noreferrer')
    expect(clicked?.href).toBe('https://portal.example.test/auto-login?transferId=abc')
    expect(document.querySelector('a[target="_blank"]')).toBeNull()
  })

  it('opens an http address', () => {
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined)
    expect(openInNewTab('http://localhost:5183/auto-login')).toBe(true)
    expect(click).toHaveBeenCalledOnce()
  })

  it.each(['', 'not a url', '/auto-login', 'javascript:alert(1)', 'data:text/html,hi', 'ftp://example.test/file'])('refuses %j and opens nothing', (address) => {
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined)
    expect(openInNewTab(address)).toBe(false)
    expect(click).not.toHaveBeenCalled()
  })
})
