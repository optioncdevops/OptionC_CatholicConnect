import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { useBlocker } from 'react-router-dom'
import type { UnsavedChangesDialogProps } from '@app/components/ui/UnsavedChangesDialog'

/** What the guard hands back: the props of `UnsavedChangesDialog` and the two functions a form calls. */
export interface UnsavedChangesGuard {
  /** Spread them on `<UnsavedChangesDialog id="dlgDiscardChanges" {...guard.dialogProps} />`. */
  dialogProps: UnsavedChangesDialogProps
  /** For the Cancel button (or any in-page "leave" action): runs `leave` at once when the form is clean, asks first when it has unsaved changes. */
  requestLeave: (leave: () => void) => void
  /** Call it right before navigating away after a successful save: the guard then lets that one navigation through (the form is still marked dirty at that moment). */
  allowLeave: () => void
}

/**
 * Guards a form against losing unsaved changes. While `isDirty` is true it (1) asks before any in-app navigation (menu link, back button, a
 * link) through the router's blocker, (2) asks before the tab is closed or reloaded (`beforeunload`, with the browser's own text), and (3)
 * gives the Cancel button `requestLeave`. The question is `UnsavedChangesDialog` ("Discard Changes?", Stay / Discard). A form with no changes is never blocked.
 */
export function useUnsavedChangesGuard(isDirty: boolean): UnsavedChangesGuard {
  const allowed = useRef(false)
  const pendingLeave = useRef<(() => void) | null>(null)
  const [asking, setAsking] = useState(false)

  const blocker = useBlocker(({ currentLocation, nextLocation }) => (
    isDirty && !allowed.current && (currentLocation.pathname !== nextLocation.pathname || currentLocation.search !== nextLocation.search)
  ))

  useEffect(() => {
    if (!isDirty) return
    const onBeforeUnload = (event: BeforeUnloadEvent) => { event.preventDefault() }
    window.addEventListener('beforeunload', onBeforeUnload)
    return () => { window.removeEventListener('beforeunload', onBeforeUnload) }
  }, [isDirty])

  const requestLeave = useCallback((leave: () => void) => {
    if (!isDirty) { leave(); return }
    pendingLeave.current = leave
    setAsking(true)
  }, [isDirty])

  const allowLeave = useCallback(() => { allowed.current = true }, [])

  const dialogProps = useMemo<UnsavedChangesDialogProps>(() => ({
    open: asking || blocker.state === 'blocked',
    onConfirm: () => {
      allowed.current = true
      setAsking(false)
      if (blocker.state === 'blocked') blocker.proceed()
      else pendingLeave.current?.()
      pendingLeave.current = null
    },
    onCancel: () => {
      setAsking(false)
      pendingLeave.current = null
      if (blocker.state === 'blocked') blocker.reset()
    },
  }), [asking, blocker])

  return { dialogProps, requestLeave, allowLeave }
}
