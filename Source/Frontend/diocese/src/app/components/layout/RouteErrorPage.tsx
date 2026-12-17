import { useEffect, useState } from 'react'
import { useRouteError } from 'react-router-dom'
import { PageSpinner } from '@app/components/ui'
import { ErrorNotice } from './ErrorNotice'

/** When the page was last reloaded by itself for a missing page file, in this window. */
const RELOAD_KEY = 'cc.chunkReloadAt'

/** A second failure within this time is not a new release: the notice is shown instead of reloading again. */
const RELOAD_PAUSE_MS = 60_000

/** The messages of Chrome and Edge, Firefox and Safari for a page file that can no longer be downloaded (a new version was released while the app was open). */
const MISSING_PAGE_FILE = /dynamically imported module|Importing a module script failed/i

/** Whether one reload is likely to help: a page file is missing and the window was not reloaded for it a moment ago. A browser that blocks storage never reloads by itself. */
const canReloadFor = (error: unknown): boolean => {
  if (!(error instanceof Error) || !MISSING_PAGE_FILE.test(error.message)) return false
  try {
    return Date.now() - Number(globalThis.sessionStorage.getItem(RELOAD_KEY) ?? 0) > RELOAD_PAUSE_MS
  } catch {
    return false
  }
}

/**
 * The error page of the router: shown when a page or its file cannot be loaded, in place of the router's own developer page. A page file that is missing after a new release
 * is loaded by reloading the app once; anything else shows the same notice as `ErrorBoundary`.
 */
export function RouteErrorPage() {
  const error = useRouteError()
  const [reloading] = useState(() => canReloadFor(error))

  useEffect(() => {
    console.error('Unhandled route error', error)
    if (!reloading) return
    globalThis.sessionStorage.setItem(RELOAD_KEY, String(Date.now()))
    globalThis.location.reload()
  }, [error, reloading])

  return reloading ? <PageSpinner /> : <ErrorNotice />
}
