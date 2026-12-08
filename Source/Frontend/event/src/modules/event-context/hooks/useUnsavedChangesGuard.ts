import { useCallback, useMemo, useState } from 'react'

/** The props the `ConfirmDialog` of the guard takes (spread them and add the dialog `id`). */
export interface UnsavedChangesDialogProps {
  open: boolean
  title: string
  message: string
  confirmLabel: string
  cancelLabel: string
  /** The answers are Keep Editing and Discard, not No and Yes (a choice between two ways, not a plain yes / no). */
  answers: 'labels'
  onConfirm: () => void
  onCancel: () => void
}

/**
 * Asks before a form is left with unsaved changes. `requestLeave` leaves at once when the form is clean and opens the question when it is
 * dirty; `dialogProps` are the props of the `ConfirmDialog` that asks it. Use it for the Cancel button of a form (a saved form leaves directly).
 */
export function useUnsavedChangesGuard(isDirty: boolean, leave: () => void): { requestLeave: () => void; dialogProps: UnsavedChangesDialogProps } {
  const [asking, setAsking] = useState(false)
  const requestLeave = useCallback(() => {
    if (isDirty) setAsking(true)
    else leave()
  }, [isDirty, leave])
  const dialogProps = useMemo<UnsavedChangesDialogProps>(() => ({
    open: asking,
    title: 'Discard Changes',
    message: 'You have unsaved changes. If you leave now, they will be lost.',
    confirmLabel: 'Discard',
    cancelLabel: 'Keep Editing',
    answers: 'labels',
    onConfirm: () => { setAsking(false); leave() },
    onCancel: () => { setAsking(false) },
  }), [asking, leave])
  return { requestLeave, dialogProps }
}
