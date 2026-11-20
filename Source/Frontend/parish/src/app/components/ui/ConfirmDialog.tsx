import type { ReactNode } from 'react'
import { Check, Trash2, X } from '@app/components/icons/fontAwesome'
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
  /** The icon of the confirm button when the default of the tone does not fit (danger: a trash can, otherwise a check mark). */
  confirmIcon?: ReactNode
  loading?: boolean
  onConfirm: () => void
  onCancel: () => void
}

/** A yes / no question before an action that cannot be undone. */
export function ConfirmDialog({ id, open, title, message, confirmLabel = 'Confirm', cancelLabel = 'Cancel', tone = 'primary', confirmIcon, loading, onConfirm, onCancel }: ConfirmDialogProps) {
  return (
    <Modal
      id={id}
      open={open}
      onClose={onCancel}
      title={title}
      size="sm"
      footer={
        <>
          <Button id={id ? `${id}Confirm` : undefined} variant={tone === 'danger' ? 'danger' : 'primary'} startIcon={confirmIcon ?? (tone === 'danger' ? <Trash2 className="size-4" /> : <Check className="size-4" />)} onClick={onConfirm} loading={loading}>{confirmLabel}</Button>
          <Button id={id ? `${id}Cancel` : undefined} variant="outline" startIcon={<X className="size-4" />} onClick={onCancel} disabled={loading}>{cancelLabel}</Button>
        </>
      }
    >
      <div className="text-sm text-fg-muted">{message}</div>
    </Modal>
  )
}
