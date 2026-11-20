import { useMemo } from 'react'
import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import type { MeetingActionItemFormRow, MeetingLookup } from '../../types/Meeting.types'
import { emptyActionItemRow } from '../../utils/meetingUtils'
import { MEETING_FIELD_LIMITS, actionItemRowSchema } from '../../validators/Meeting.validator'

export interface ActionItemDialogProps {
  open: boolean
  /** The row to edit; undefined for an add. */
  row?: MeetingActionItemFormRow
  /** The active members of the ministry ("Name (Role)"). */
  responsible: MeetingLookup[]
  pageTitle: string
  onSave: (row: MeetingActionItemFormRow) => void
  onClose: () => void
}

/**
 * "Add Action Item" / "Edit Action Item" (legacy action item row): the item, the responsible person (an active member of the ministry) and the deadline. The
 * row is kept in the meeting form and saved with it.
 */
export function ActionItemDialog({ open, row, responsible, pageTitle, onSave, onClose }: ActionItemDialogProps) {
  //#region Form
  const schema = useMemo(() => actionItemRowSchema(), [])
  const { control, handleSubmit } = useForm<MeetingActionItemFormRow>({ resolver: zodResolver(schema), defaultValues: row ?? emptyActionItemRow() })
  const choices = useMemo(() => {
    const list = responsible.map((person) => ({ value: idToText(person.id), label: person.name }))
    return row && row.responsibleMinistryMemberId !== '' && !list.some((choice) => choice.value === row.responsibleMinistryMemberId)
      ? [...list, { value: row.responsibleMinistryMemberId, label: row.responsibleName }]
      : list
  }, [responsible, row])
  //#endregion

  //#region Handlers
  const onValid = (values: MeetingActionItemFormRow) => {
    onSave({ ...values, item: values.item.trim(), responsibleName: choices.find((choice) => choice.value === values.responsibleMinistryMemberId)?.label ?? '' })
  }

  const onInvalid = (errors: FieldErrors<MeetingActionItemFormRow>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgActionItem" open={open} onClose={onClose} title={row ? 'Edit Action Item' : 'Add Action Item'}>
      <Form id="formActionItem" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormTextField control={control} id="txtActionItem" name="item" label="Action Item" required autoFocus placeholder="Enter action item" maxLength={MEETING_FIELD_LIMITS.actionItem} />
        <FormSelect control={control} id="ddlResponsiblePerson" name="responsibleMinistryMemberId" label="Responsible Person" required placeholder="Select responsible person" options={choices} />
        <FormTextField control={control} id="dtpDeadline" name="deadline" label="Deadline" type="date" required placeholder="Select deadline" />
        <FormRequiredNote id="txtActionItemRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Check} />} id="btnSaveActionItem" type="submit" variant="primary">Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelActionItem" variant="outline" onClick={onClose}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
