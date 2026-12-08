/**
 * Opens an address in a new browser tab; the new page gets no access to this one (`noopener`, `noreferrer`). Only an absolute http or https address is opened
 * (a `javascript:` or relative address is refused): it returns `true` when the tab was asked for and `false` otherwise. Call it right after the click or after the
 * awaited answer of the click, so the browser still counts it as the user's action and does not block it as a pop-up.
 */
export const openInNewTab = (address: string): boolean => {
  let url: URL
  try {
    url = new URL(address)
  } catch {
    return false
  }
  if (url.protocol !== 'https:' && url.protocol !== 'http:') return false
  const link = document.createElement('a')
  link.href = url.href
  link.target = '_blank'
  link.rel = 'noopener noreferrer'
  document.body.appendChild(link)
  link.click()
  link.remove()
  return true
}
