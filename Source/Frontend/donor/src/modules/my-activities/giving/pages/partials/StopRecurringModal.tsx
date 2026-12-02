import { useMemo, useState } from 'react'
import { Square, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote } from '@app/components/form'
import { FormTextField, FormTextarea } from '@app/components/formControls'
import { Fact } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useStopSchedule } from '../../hooks/useGiving'
import type { RecurringGiving, StopFormValues } from '../../types/Giving.types'
import { emptyStopForm, eventOrOrganization, toStopInput } from '../../utils/givingUtils'
import { GIVING_FIELD_LIMITS, stopSchema } from '../../validators/Giving.validator'

interface StopRecurringModalProps {
  /** The schedule being stopped; `null` closes the dialog. */
  schedule: RecurringGiving | null
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog; mounted only while the dialog is open, so every opening starts with today and no comment. */
function StopRecurringForm({ schedule, pageTitle, onClose }: { schedule: RecurringGiving; pageTitle: string; onClose: () => void }) {
  //#region Hooks
  const stop = useStopSchedule()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const today = todayIsoDate()
  //#endregion

  //#region Form
  const schema = useMemo(() => stopSchema(today), [today])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StopFormValues>({ resolver: zodResolver(schema), defaultValues: emptyStopForm(today) })
  //#endregion

  //#region Handlers
  const handleValid = async (values: StopFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await stop.mutateAsync(toStopInput(schedule.scheduleId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<StopFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formStopRecurring" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtStopRecurringRequiredNote" placement="inline" />
      <Fact id="txtStopEventName" label="Event Name" value={eventOrOrganization(schedule)} />
      <FormTextField id="dtpStopOn" control={control} name="stopOn" label="Stop On" type="date" required autoFocus min={today} placeholder="Select stop on" />
      <FormTextarea id="txtaStopComments" control={control} name="comments" label="Comments" placeholder="Enter comments" maxLength={GIVING_FIELD_LIMITS.stopComments} showCount />
      <FormActions variant="inline">
        <Button id="btnStopRecurringConfirm" type="submit" variant="danger" startIcon={<Icon as={Square} />} loading={isSubmitting}>Stop</Button>
        <Button id="btnCancelStopRecurring" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/**
 * Stop Recurring (legacy dialog of My Giving): Event Name, Stop On (today or later, required) and Comments (at most 200); the open instalments
 * dated on or after Stop On are cancelled by the API, whose message is shown as a toast.
 */
export function StopRecurringModal({ schedule, pageTitle, onClose }: StopRecurringModalProps) {
  return (
    <Modal id="dlgStopRecurring" open={schedule !== null} onClose={onClose} title="Stop Recurring" size="md">
      {schedule && <StopRecurringForm schedule={schedule} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
}
