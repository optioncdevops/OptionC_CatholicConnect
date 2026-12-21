import { zodResolver } from '@hookform/resolvers/zod'
import { Check, Ban, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FormTextarea } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDecideApproval } from '../../hooks/useCongregationApprovals'
import type { CongregationApprovalFormValues, CongregationApprovalItem } from '../../types/Congregation.types'
import { approvalItemTitle, type CongregationKindConfig } from '../../utils/congregationUtils'
import { CONGREGATION_APPROVAL_LIMITS, congregationApprovalSchema } from '../../validators/Congregation.validator'

export interface ApprovalDecisionModalProps {
  kind: CongregationKindConfig
  item: CongregationApprovalItem
  /** True for Approve (the note is optional), false for Decline (the note is required). */
  approve: boolean
  onClose: () => void
}

/** The Approve / Decline dialog of a pending item (RC8): what was proposed and a note. The toast shows the API's message; the dialog closes after a successful save. */
export function ApprovalDecisionModal({ kind, item, approve, onClose }: ApprovalDecisionModalProps) {
  //#region Hooks
  const decide = useDecideApproval(kind, approve)
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<CongregationApprovalFormValues>({ mode: 'onChange', resolver: zodResolver(congregationApprovalSchema(!approve)), defaultValues: { approvalNote: '' } })
  //#endregion

  //#region Handlers
  const onValid = (values: CongregationApprovalFormValues) => {
    const note = values.approvalNote.trim()
    decide.mutate({ itemKind: item.itemKind, id: item.id, approvalNote: note === '' ? undefined : note }, {
      onSuccess: (result) => { notify.result(kind.title, result); onClose() },
      onError: (e) => { notify.failure(kind.title, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<CongregationApprovalFormValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  const action = approve ? 'Approve' : 'Decline'
  return (
    <Modal
      id={`dlg${action}${kind.label}Approval`}
      open
      onClose={onClose}
      title={approve ? 'Approve Item' : 'Decline Item'}
      footer={(
        <>
          <Button id={`btnConfirm${action}${kind.label}Approval`} variant={approve ? 'primary' : 'danger'} startIcon={<Icon as={approve ? Check : Ban} />} loading={decide.isPending} onClick={() => { void submit() }}>{action}</Button>
          <Button id={`btnCancel${action}${kind.label}Approval`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <Text id="txtApprovalItem">{approvalItemTitle(item)}</Text>
        <FormTextarea id="txtApprovalNote" control={control} name="approvalNote" label="Note" required={!approve} rows={4} maxLength={CONGREGATION_APPROVAL_LIMITS.approvalNote} showCount placeholder="Enter a note" />
      </Stack>
    </Modal>
  )
  //#endregion
}
