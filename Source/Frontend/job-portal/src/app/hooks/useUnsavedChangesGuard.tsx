import { useEffect, type ReactNode } from 'react'
import { useBlocker } from 'react-router-dom'
import { LogOut } from '@app/components/icons/fontAwesome'
import { ConfirmDialog } from '@app/components/ui/ConfirmDialog'

export interface UnsavedChangesGuardOptions {
  /** The form holds changes that are not saved (react-hook-form `formState.isDirty`). A pristine form never blocks. */
  dirty: boolean
  /** The form is being saved (`formState.isSubmitting`): navigation after a successful save is not blocked. */
  submitting?: boolean
}

/**
 * Warns before the person leaves a form with unsaved changes: in-app navigation asks "Leave Without Saving?" in a dialog and a refresh or a tab close
 * shows the browser's own prompt. Returns the dialog element, which the caller renders (`Form` does it). Nothing is registered while the form is not dirty.
 */
export function useUnsavedChangesGuard({ dirty, submitting = false }: UnsavedChangesGuardOptions): ReactNode {
  const active = dirty && !submitting
  const blocker = useBlocker(active)

  useEffect(() => {
    if (!active) return undefined
    const onBeforeUnload = (event: BeforeUnloadEvent) => {
      event.preventDefault()
      event.returnValue = ''
    }
    window.addEventListener('beforeunload', onBeforeUnload)
    return () => { window.removeEventListener('beforeunload', onBeforeUnload) }
  }, [active])

  if (blocker.state !== 'blocked') return null
  return (
    <ConfirmDialog
      id="dlgUnsavedChanges"
      open
      title="Leave Without Saving?"
      message="You have changes that are not saved. If you leave now, they will be lost."
      tone="warning"
      confirmIcon={<LogOut className="size-4" />}
      confirmLabel="Leave"
      cancelLabel="Stay On Page"
      answers="labels"
      onConfirm={() => { blocker.proceed() }}
      onCancel={() => { blocker.reset() }}
    />
  )
}
