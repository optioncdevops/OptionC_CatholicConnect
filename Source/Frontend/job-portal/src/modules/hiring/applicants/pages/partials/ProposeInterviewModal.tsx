import { useMemo, useState } from 'react'
import { CalendarPlus, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRadioGroup, FormRequiredNote, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { Grid, Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useProposeInterview } from '../../hooks/useApplicants'
import type { InterviewFormValues } from '../../types/Applicant.types'
import { emptyInterviewForm, minutesAhead, timeZoneOptions, toInterviewInput } from '../../utils/applicantUtils'
import { HIRING_LIMITS, INTERVIEW_MODE, INTERVIEW_MODE_OPTIONS, interviewSchema } from '../../validators/Applicant.validator'

export interface ProposeInterviewModalProps {
  /** The application to propose to; null keeps the dialog closed. */
  applicationId: number | null
  pageTitle: string
  onClose: () => void
}

interface ProposeInterviewFormProps extends Omit<ProposeInterviewModalProps, 'applicationId'> {
  applicationId: number
}

/** The interview form (PHASE.md JP5 D5-9): date, time and zone (the browser's by default), length, mode, place or link (`https` only) and a note. */
function ProposeInterviewForm({ applicationId, pageTitle, onClose }: ProposeInterviewFormProps) {
  //#region Hooks
  const propose = useProposeInterview()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const zones = useMemo(() => timeZoneOptions(), [])
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<InterviewFormValues>({ resolver: zodResolver(interviewSchema(minutesAhead)), defaultValues: emptyInterviewForm() })
  const mode = useWatch({ control, name: 'mode' })
  //#endregion

  //#region Handlers
  const onValid = async (values: InterviewFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await propose.mutateAsync(toInterviewInput(applicationId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<InterviewFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formProposeInterview" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <Grid cols={3}>
        <FormTextField control={control} id="dtpInterviewDate" name="date" label="Date" type="date" required autoFocus placeholder="Select date" min={todayIsoDate()} />
        <FormTextField control={control} id="txtInterviewTime" name="time" label="Time" type="time" required placeholder="Select time" />
        <FormSelect control={control} id="ddlInterviewTimeZone" name="timeZoneId" label="Time Zone" options={zones} required placeholder="Select time zone" clearable={false} />
      </Grid>
      <Grid cols={2}>
        <FormTextField control={control} id="txtInterviewDuration" name="durationMinutes" label="Length In Minutes" type="number" required placeholder="Enter length in minutes"
          min={HIRING_LIMITS.durationMin} max={HIRING_LIMITS.durationMax} />
        <FormRadioGroup control={control} id="rdoInterviewMode" name="mode" legend="Mode" options={INTERVIEW_MODE_OPTIONS} inline required />
      </Grid>
      <Show when={mode === INTERVIEW_MODE.online}>
        <FormTextField control={control} id="txtInterviewMeetingLink" name="meetingLink" label="Meeting Link" type="url" required placeholder="Enter meeting link" maxLength={HIRING_LIMITS.meetingLink} />
      </Show>
      <Show when={mode !== INTERVIEW_MODE.online}>
        <FormTextField control={control} id="txtInterviewLocation" name="location" label={mode === INTERVIEW_MODE.phone ? 'Phone Number And Who Calls' : 'Address'} required
          placeholder={mode === INTERVIEW_MODE.phone ? 'Enter phone number and who calls' : 'Enter address'} maxLength={HIRING_LIMITS.location} />
      </Show>
      <FormTextarea control={control} id="txtaInterviewNote" name="note" label="Note" rows={3} maxLength={HIRING_LIMITS.interviewNote} showCount placeholder="Enter note" />
      <FormRequiredNote id="txtProposeInterviewRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={CalendarPlus} />} id="btnConfirmProposeInterview" type="submit" variant="primary" loading={isSubmitting}>Propose</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelProposeInterview" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Propose Interview" for a shortlisted applicant. A refused proposal (one already waiting, not shortlisted, a rule) stays in the dialog with the API's message. */
export function ProposeInterviewModal({ applicationId, pageTitle, onClose }: ProposeInterviewModalProps) {
  //#region Render
  return (
    <Modal id="dlgProposeInterview" open={applicationId !== null} onClose={onClose} title="Propose Interview" size="lg">
      {applicationId !== null ? <ProposeInterviewForm key={applicationId} applicationId={applicationId} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
