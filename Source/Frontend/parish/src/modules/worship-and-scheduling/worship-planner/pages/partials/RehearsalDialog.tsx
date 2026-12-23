import { useMemo } from 'react'
import { Clock, X, Save } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextField, FormTextarea } from '@app/components/formControls'
import { Row, Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useRehearsalOptions, useSaveRehearsal } from '../../hooks/useWorshipPlanner'
import type { RehearsalFormValues, RehearsalRow, WorshipSetting } from '../../types/WorshipPlanner.types'
import { defaultTimes, emptyRehearsal, hasDefaults, toRehearsalFormValues, toRehearsalInput } from '../../utils/worshipPlannerUtils'
import { REHEARSAL_STATUS_OPTIONS, WORSHIP_FIELD_LIMITS, rehearsalSchema } from '../../validators/WorshipPlanner.validator'

export interface RehearsalDialogProps {
  serviceId: number
  /** The rehearsal to edit; undefined for an add. */
  row?: RehearsalRow
  defaults?: WorshipSetting
  pageTitle: string
  onClose: () => void
}

/**
 * "Add Rehearsal" / "Edit Rehearsal" (legacy `AddRehersal`): the title, the schedule item, the date, the start and end times (the rehearsal defaults of the
 * settings applied on request, P48), the status and the description.
 */
export function RehearsalDialog({ serviceId, row, defaults, pageTitle, onClose }: RehearsalDialogProps) {
  //#region Hooks
  const items = useRehearsalOptions(serviceId)
  const save = useSaveRehearsal()
  //#endregion

  //#region Form
  const { control, handleSubmit, getValues, setValue, formState: { isSubmitting } } = useForm<RehearsalFormValues>({
    resolver: zodResolver(rehearsalSchema),
    defaultValues: row ? toRehearsalFormValues(row) : emptyRehearsal(),
  })
  const choices = useMemo(() => (items.data ?? []).map((item) => ({ value: idToText(item.id), label: `${idToText(item.orderNo)}. ${item.title}` })), [items.data])
  //#endregion

  //#region Handlers
  const applyDefaults = (special: boolean) => {
    const times = defaultTimes(defaults, getValues('rehearsalDate'), 'rehearsal', special)
    setValue('startsAt', times.startsAt, { shouldValidate: true })
    setValue('endsAt', times.endsAt, { shouldValidate: true })
  }

  const onValid = async (v: RehearsalFormValues) => {
    try {
      notify.result(pageTitle, await save.mutateAsync({ id: row?.id, create: toRehearsalInput(serviceId, v) }))
      onClose()
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }

  const onInvalid = (errors: FieldErrors<RehearsalFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgRehearsal" open onClose={onClose} title={row ? 'Edit Rehearsal' : 'Add Rehearsal'}>
      <Form id="formRehearsal" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormTextField control={control} id="txtRehearsalTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={WORSHIP_FIELD_LIMITS.rehearsalTitle} />
        <FormSelect control={control} id="ddlRehearsalSchedule" name="itemId" label="Schedule" required placeholder="Select schedule" options={choices} hint={choices.length === 0 ? 'Add a schedule item on the Schedules tab first.' : undefined} />
        <FormTextField control={control} id="dtpRehearsalDate" name="rehearsalDate" label="Rehearsal Date" type="date" required placeholder="Select rehearsal date" />
        <FormTextField control={control} id="txtRehearsalStartsAt" name="startsAt" label="Start Time" type="time" placeholder="Select start time" />
        <FormTextField control={control} id="txtRehearsalEndsAt" name="endsAt" label="End Time" type="time" placeholder="Select end time" />
        <Show when={hasDefaults(defaults)}>
          <Row gap={2}>
            <Button id="btnApplyRehearsalDefaults" variant="outline" startIcon={<Icon as={Clock} />} onClick={() => { applyDefaults(false) }}>Apply Default Times</Button>
            <Button id="btnApplyRehearsalSpecialTimes" variant="outline" startIcon={<Icon as={Clock} />} onClick={() => { applyDefaults(true) }}>Apply Special Day Times</Button>
          </Row>
        </Show>
        <FormSelect control={control} id="ddlRehearsalStatus" name="statusId" label="Status" required placeholder="Select status" options={[...REHEARSAL_STATUS_OPTIONS]} />
        <FormTextarea control={control} id="txtaRehearsalDescription" name="description" label="Description" placeholder="Enter description" rows={3} maxLength={WORSHIP_FIELD_LIMITS.description} />
        <FormRequiredNote id="txtRehearsalRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveRehearsal" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelRehearsal" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}