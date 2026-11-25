import type { ReactNode } from 'react'
import { Check, CircleAlert, Trash2, TriangleAlert, X } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'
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
  /** `primary` a plain question, `warning` a step that throws work away (unsaved changes), `danger` a deletion. The two latter make the confirm button red. */
  tone?: 'primary' | 'warning' | 'danger'
  /** The icon of the confirm button when the default of the tone does not fit (danger: a trash can, otherwise a check mark). */
  confirmIcon?: ReactNode
  loading?: boolean
  onConfirm: () => void
  onCancel: () => void
}

const CHIP = {
  primary: 'bg-primary-600/10 text-primary-700 ring-primary-600/15 dark:text-primary-300',
  warning: 'bg-warning-600/15 text-warning-700 ring-warning-600/20 dark:text-warning-400',
  danger: 'bg-danger-600/10 text-danger-700 ring-danger-600/15 dark:text-danger-400',
} as const

/** A yes / no question before an action that cannot be undone: a tinted icon chip of the tone beside the message, the safe answer (Cancel) first and the confirm button last. */
export function ConfirmDialog({ id, open, title, message, confirmLabel = 'Confirm', cancelLabel = 'Cancel', tone = 'primary', confirmIcon, loading, onConfirm, onCancel }: ConfirmDialogProps) {
  const GlyphIcon = tone === 'danger' ? Trash2 : tone === 'warning' ? TriangleAlert : CircleAlert
  return (
    <Modal
      id={id}
      open={open}
      onClose={onCancel}
      title={title}
      size="sm"
      footer={
        <>
          <Button id={id ? `${id}Confirm` : undefined} variant={tone === 'primary' ? 'primary' : 'danger'} startIcon={confirmIcon ?? (tone === 'primary' ? <Check className="size-4" /> : <Trash2 className="size-4" />)} onClick={onConfirm} loading={loading}>{confirmLabel}</Button>
          <Button id={id ? `${id}Cancel` : undefined} variant="outline" startIcon={<X className="size-4" />} onClick={onCancel} disabled={loading}>{cancelLabel}</Button>
        </>
      }
    >
      <div className="flex items-start gap-4">
        <span className={cn('flex size-11 shrink-0 items-center justify-center rounded-full ring-4', CHIP[tone])} aria-hidden><GlyphIcon className="size-5" /></span>
        <div className="min-w-0 pt-0.5 text-base leading-6 text-fg-muted">{message}</div>
      </div>
    </Modal>
  )
}
