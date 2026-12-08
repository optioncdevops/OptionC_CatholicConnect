import { Ban, RotateCcw } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { ConfirmDialog, Icon } from '@app/components/ui'
import { useSetCircularStatus } from '../hooks/useCircular'
import { isWithdrawnCircular, toggledCircularStatus } from '../utils/circularUtils'

/** The circular Withdraw or Republish is asked for. */
export interface CircularStatusTarget {
  id: number
  title: string
  status: number
}

export interface CircularStatusDialogProps {
  /** The circular to withdraw (when published) or republish (when withdrawn); null keeps the dialog closed. */
  target: CircularStatusTarget | null
  pageTitle: string
  onClose: () => void
}

/**
 * Withdraw or Republish of one circular, asked first (list row and view actions; the form offers only Draft and Published). A withdrawn circular stays visible to its
 * readers with a "Withdrawn" badge and can no longer be acknowledged. The outcome is the API's message.
 */
export function CircularStatusDialog({ target, pageTitle, onClose }: CircularStatusDialogProps) {
  //#region Hooks
  const setStatus = useSetCircularStatus()
  //#endregion

  //#region Functions
  const republish = target ? isWithdrawnCircular(target.status) : false
  //#endregion

  //#region Handlers
  const confirm = () => {
    if (!target) return
    setStatus.mutate({ id: target.id, status: toggledCircularStatus(target.status) }, {
      onSuccess: (result) => { notify.result(pageTitle, result); onClose() },
      onError: (e) => { notify.failure(pageTitle, e); onClose() },
    })
  }
  //#endregion

  //#region Render
  return (
    <ConfirmDialog
      id={republish ? 'dlgRepublishCircular' : 'dlgWithdrawCircular'}
      open={target !== null}
      title={republish ? 'Republish Circular' : 'Withdraw Circular'}
      message={republish ? 'Are you sure to publish this Circular again?' : 'Are you sure to withdraw this Circular?'}
      recordName={target?.title}
      confirmLabel={republish ? 'Republish' : 'Withdraw'}
      confirmIcon={<Icon as={republish ? RotateCcw : Ban} />}
      tone={republish ? 'primary' : 'warning'}
      loading={setStatus.isPending}
      onConfirm={confirm}
      onCancel={onClose}
    />
  )
  //#endregion
}
