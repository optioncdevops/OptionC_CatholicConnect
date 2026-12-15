import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowRightLeft, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FormRequiredNote, FormSelect, FormTextarea, FormTextField, InputField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useMemberPresences, useTransferMember } from '../hooks/useMembers'
import type { MemberTransferFormValues } from '../types/Member.types'
import { EMPTY_TRANSFER, memberName, toPresenceOptions, toTransferInput } from '../utils/memberUtils'
import { MEMBER_FIELD_LIMITS, memberTransferSchema } from '../validators/Member.validator'

export interface TransferMemberModalProps {
  /** The page title: the title of every toast (rule F-11). */
  pageTitle: string
  member: { id: number; presenceId: number; dioceseName: string; firstName: string; lastName: string }
  onClose: () => void
}

/**
 * The Transfer dialog (RC18, Provincial only): the congregation's presence in another diocese, the transfer date and a note. The same person row moves to the new
 * diocese, the membership to the new presence, open assignments in the old diocese end and a history row is kept (by the API). It closes after a successful transfer.
 */
export function TransferMemberModal({ pageTitle, member, onClose }: TransferMemberModalProps) {
  //#region Hooks
  const presences = useMemberPresences()
  const transfer = useTransferMember()
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<MemberTransferFormValues>({ resolver: zodResolver(memberTransferSchema(member.presenceId)), defaultValues: EMPTY_TRANSFER })
  //#endregion

  //#region Functions
  const targets = toPresenceOptions((presences.data ?? []).filter((presence) => presence.id !== member.presenceId))
  //#endregion

  //#region Handlers
  const onValid = (values: MemberTransferFormValues) => {
    transfer.mutate(toTransferInput(member.id, values), {
      onSuccess: (result) => { notify.result(pageTitle, result); onClose() },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<MemberTransferFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgTransferMember"
      open
      onClose={onClose}
      title="Transfer Member"
      footer={(
        <>
          <Button id="btnConfirmTransferMember" variant="primary" startIcon={<Icon as={ArrowRightLeft} />} loading={transfer.isPending} onClick={() => { void submit() }}>Transfer</Button>
          <Button id="btnCancelTransferMember" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormRequiredNote id="txtRequiredNote" />
        <Text id="txtTransferMemberName" weight="semibold">{memberName(member)}</Text>
        <InputField id="txtTransferCurrentDiocese" label="Current Diocese" value={member.dioceseName} readOnly disabled />
        <FormSelect id="ddlTransferDiocese" control={control} name="presenceId" label="New Diocese" required placeholder="Select new diocese" options={targets} loading={presences.isFetching} />
        <FormTextField id="dtpTransferDate" control={control} name="transferDate" label="Transfer Date" type="date" required placeholder="Select transfer date" max={todayIsoDate()} />
        <FormTextarea id="txtaTransferNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={MEMBER_FIELD_LIMITS.transferNotes} />
      </Stack>
    </Modal>
  )
  //#endregion
}
