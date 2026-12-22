import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FormSelect, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useMeetingOptions } from '../../hooks/useMeetings'
import type { MeetingActionItemDialogValues, MeetingActionItemRow } from '../../types/Meeting.types'
import type { ActivityOwnerConfig } from '../../utils/activityUtils'
import { toResponsibleOptions } from '../../utils/meetingUtils'
import { MEETING_FIELD_LIMITS, actionItemSchema } from '../../validators/Meeting.validator'

const EMPTY_DIALOG: MeetingActionItemDialogValues = { item: '', responsibleUserId: '', deadline: '' }

export interface MeetingActionItemDialogProps {
  owner: ActivityOwnerConfig
  ownerId: number
  /** The action item being edited, or undefined for a new one. */
  row: MeetingActionItemRow | undefined
  /** The day of the meeting (`yyyy-MM-dd`, or `''` while it is not chosen): no deadline is before it. */
  meetingDay: string
  onSave: (values: MeetingActionItemDialogValues, responsibleName: string) => void
  onClose: () => void
}

/**
 * The dialog of one action item (legacy "Add Action Item" row). It is mounted only while open, so it always starts from the row being edited. The responsible people are the
 * active members of the ministry, searched on the server as the user types (at most 50 rows come back); the person already chosen stays in the list.
 */
export function MeetingActionItemDialog({ owner, ownerId, row, meetingDay, onSave, onClose }: MeetingActionItemDialogProps) {
  //#region States
  const [search, setSearch] = useState('')
  //#endregion

  //#region Hooks
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const people = useMeetingOptions(owner, ownerId, debouncedSearch)
  const { control, handleSubmit } = useForm<MeetingActionItemDialogValues>({
    resolver: zodResolver(actionItemSchema(meetingDay)),
    defaultValues: row ? { item: row.item, responsibleUserId: row.responsibleUserId, deadline: row.deadline } : EMPTY_DIALOG,
  })
  //#endregion

  //#region Functions
  const responsibleOptions = toResponsibleOptions(people.data?.people ?? [], row ? { userId: row.responsibleUserId, name: row.responsibleName } : undefined)
  //#endregion

  //#region Handlers
  const onValid = (values: MeetingActionItemDialogValues) => {
    onSave(values, responsibleOptions.find((option) => option.value === values.responsibleUserId)?.label ?? row?.responsibleName ?? '')
  }

  const onInvalid = (errors: FieldErrors<MeetingActionItemDialogValues>) => {
    notify.error(owner.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgMeetingActionItem"
      open
      onClose={onClose}
      title={row ? 'Edit Action Item' : 'Add Action Item'}
      footer={(
        <>
          <Button id="btnSaveMeetingActionItem" variant="primary" startIcon={<Icon as={Save} />} onClick={() => { void submit() }}>Save</Button>
          <Button id="btnCancelMeetingActionItem" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormTextField id="txtActionItem" control={control} name="item" label="Action Item" required autoFocus placeholder="Enter action item" maxLength={MEETING_FIELD_LIMITS.item} />
        <FormSelect id="ddlActionItemResponsible" control={control} name="responsibleUserId" label="Responsible Person" required placeholder="Select responsible person" options={responsibleOptions} onSearch={setSearch} loading={people.isFetching} />
        <FormTextField id="dtpActionItemDeadline" control={control} name="deadline" label="Deadline" type="date" explainYearRange required placeholder="Select deadline" min={meetingDay || undefined} />
      </Stack>
    </Modal>
  )
  //#endregion
}
