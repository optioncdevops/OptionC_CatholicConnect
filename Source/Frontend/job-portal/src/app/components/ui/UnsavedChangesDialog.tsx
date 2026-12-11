import { Undo2 } from '@app/components/icons/fontAwesome'
import { ConfirmDialog } from './ConfirmDialog'

export interface UnsavedChangesDialogProps {
  open: boolean
  /** Leave and lose the changes (the "Discard" button). */
  onConfirm: () => void
  /** Stay on the form (the "Stay" button). */
  onCancel: () => void
}

/** The question `useUnsavedChangesGuard` asks before a form with unsaved changes is left: "Discard Changes?", with Discard and Stay. Give it an `id` (`dlgDiscardChanges`). */
export function UnsavedChangesDialog({ id, open, onConfirm, onCancel }: UnsavedChangesDialogProps & { id?: string }) {
  return (
    <ConfirmDialog
      id={id}
      open={open}
      title="Discard Changes?"
      message="You have unsaved changes. If you leave now, they will be lost."
      confirmLabel="Discard"
      cancelLabel="Stay"
      answers="labels"
      tone="danger"
      confirmIcon={<Undo2 className="size-4" />}
      onConfirm={onConfirm}
      onCancel={onCancel}
    />
  )
}
