import { renderHook } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { pageTitleText, usePageTitle } from './usePageTitle'

describe('pageTitleText', () => {
  it('joins the page title and the app name', () => {
    expect(pageTitleText('Diocese Details', 'Catholic Manager')).toBe('Diocese Details | Catholic Manager')
  })

  it('shows the app name alone when there is no title', () => {
    expect(pageTitleText(undefined, 'Catholic Manager')).toBe('Catholic Manager')
    expect(pageTitleText('   ', 'Catholic Manager')).toBe('Catholic Manager')
  })
})

describe('usePageTitle', () => {
  it('sets the tab title while the page is shown and restores the earlier one after', () => {
    document.title = 'Earlier'
    const { rerender, unmount } = renderHook(({ title }) => { usePageTitle(title) }, { initialProps: { title: 'First Page' } })
    expect(document.title.startsWith('First Page | ')).toBe(true)
    rerender({ title: 'Second Page' })
    expect(document.title.startsWith('Second Page | ')).toBe(true)
    unmount()
    expect(document.title).toBe('Earlier')
  })
})
