import type { ReactNode } from 'react'
import { Button } from './Button'
import { Modal } from './Modal'

export interface ConfirmDialogProps {
  /** Id of the dialog (`dlgDeleteUser`); its buttons get `{id}Cancel` and `{id}Confirm`. */
  id?: string
  open: boolean
  title: string
  message: ReactNode
  confirmLabel?: string
  cancelLabel?: string
  tone?: 'primary' | 'danger'
  loading?: boolean
  onConfirm: () => void
  onCancel: () => void
}

/** A yes / no question before an action that cannot be undone. */
export function ConfirmDialog({ id, open, title, message, confirmLabel = 'Confirm', cancelLabel = 'Cancel', tone = 'primary', loading, onConfirm, onCancel }: ConfirmDialogProps) {
  return (
    <Modal
      id={id}
      open={open}
      onClose={onCancel}
      title={title}
      size="sm"
      footer={
        <>
          <Button id={id ? `${id}Cancel` : undefined} variant="outline" onClick={onCancel} disabled={loading}>{cancelLabel}</Button>
          <Button id={id ? `${id}Confirm` : undefined} variant={tone === 'danger' ? 'danger' : 'primary'} onClick={onConfirm} loading={loading}>{confirmLabel}</Button>
        </>
      }
    >
      <div className="text-sm text-fg-muted">{message}</div>
    </Modal>
  )
}
