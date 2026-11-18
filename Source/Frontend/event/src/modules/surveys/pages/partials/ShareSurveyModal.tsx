import { useState } from 'react'
import { Send, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField, FormTextarea, MultiSelect, TextField } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { SurveyEventSelect } from '../../components/SurveyEventSelect'
import { useShareSurvey, useSurveyAttendeePicks } from '../../hooks/useSurveys'
import type { SurveyRow, SurveyShareFormValues } from '../../types/Survey.types'
import { emptyShare, toAttendeeOptions, toShareInput, toSurveyAttendeePickQuery } from '../../utils/surveyUtils'
import { SURVEY_CODES, SURVEY_FIELD_LIMITS, shareSchema } from '../../validators/Survey.validator'

interface ShareSurveyFormProps {
  survey: SurveyRow
  pageTitle: string
  onClose: () => void
}

/**
 * The fields of the share dialog: the event (fixed for an event survey, chosen for a default survey), the attendees of that event (a select
 * searched on the server, 1 to 200), the subject and the message. The server resolves the e-mail addresses; attendees without one are skipped.
 */
function ShareSurveyForm({ survey, pageTitle, onClose }: ShareSurveyFormProps) {
  //#region Hooks
  const share = useShareSurvey()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [text, setText] = useState('')
  const [known, setKnown] = useState<Record<string, string>>({})
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { errors, isSubmitting } } = useForm<SurveyShareFormValues>({
    resolver: zodResolver(shareSchema),
    defaultValues: emptyShare(survey.eventId),
  })
  const eventValue = useWatch({ control, name: 'eventId' })
  const attendeeIds = useWatch({ control, name: 'attendeeIds' })
  //#endregion

  //#region Functions
  const eventId = toPositiveInt(eventValue) ?? 0
  const search = useDebounce(text, appConfig.searchDebounceMs)
  const picks = useSurveyAttendeePicks(toSurveyAttendeePickQuery(eventId, search))
  const found = toAttendeeOptions(picks.data)
  const kept = attendeeIds.filter((id) => !found.some((option) => option.value === id)).map((id) => ({ value: id, label: known[id] ?? id }))
  const options = [...kept, ...found]
  //#endregion

  //#region Handlers
  const chooseEvent = (value: string | null) => {
    setValue('eventId', value ?? SURVEY_CODES.defaultEvent, { shouldValidate: true })
    setValue('attendeeIds', [])
    setKnown({})
  }

  const chooseAttendees = (values: string[]) => {
    setValue('attendeeIds', values, { shouldValidate: true })
    setKnown((current) => ({ ...current, ...Object.fromEntries(found.filter((option) => values.includes(option.value)).map((option) => [option.value, option.label])) }))
  }

  const onValid = async (values: SurveyShareFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await share.mutateAsync({ id: survey.id, eventId, input: toShareInput(values) }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (invalid: FieldErrors<SurveyShareFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(invalid))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formShareSurvey" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Alert tone="warning" title="No Mail Is Sent">E-mail sending is switched off. Sharing only records the invitation of each attendee as Not Sent; nobody receives a message yet.</Alert>
      <FormRequiredNote id="txtShareSurveyRequiredNote" placement="inline" />
      <Show when={survey.eventId !== null}>
        <TextField id="txtShareSurveyEvent" label="Event" value={survey.eventName ?? ''} readOnly disabled />
      </Show>
      <Show when={survey.eventId === null}>
        <SurveyEventSelect
          id="ddlShareSurveyEvent"
          label="Event"
          placeholder="Select event"
          required
          clearable={false}
          value={eventValue === SURVEY_CODES.defaultEvent ? null : eventValue}
          error={errors.eventId?.message}
          onChange={chooseEvent}
        />
      </Show>
      <MultiSelect
        id="ddlShareSurveyAttendees"
        label="Attendees"
        placeholder="Select attendees"
        hint="Attendees without an email address are skipped."
        required
        disabled={eventId === 0}
        options={options}
        value={attendeeIds}
        loading={picks.isFetching}
        error={errors.attendeeIds?.message}
        onSearch={setText}
        onChange={chooseAttendees}
      />
      <FormTextField control={control} id="txtShareSurveySubject" name="subject" label="Subject" required autoFocus placeholder="Enter subject" maxLength={SURVEY_FIELD_LIMITS.subject} autoComplete="off" />
      <FormTextarea control={control} id="txtaShareSurveyMessage" name="message" label="Message" required placeholder="Enter message" rows={5} maxLength={SURVEY_FIELD_LIMITS.message} showCount />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Send} />} id="btnShareSurvey" type="submit" variant="primary" loading={isSubmitting}>Share</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelShareSurvey" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface ShareSurveyModalProps {
  /** The published survey to share; `null` while the dialog is closed. */
  survey: SurveyRow | null
  pageTitle: string
  onClose: () => void
}

/** "Share Survey": records the invitation of the chosen attendees of an event (the mail is off, so the invitations are recorded as Not Sent). */
export function ShareSurveyModal({ survey, pageTitle, onClose }: ShareSurveyModalProps) {
  //#region Render
  return (
    <Modal id="dlgShareSurvey" open={survey !== null} onClose={onClose} title="Share Survey" description={survey?.title} size="lg">
      <Show when={survey}>
        {survey ? <ShareSurveyForm key={survey.id} survey={survey} pageTitle={pageTitle} onClose={onClose} /> : null}
      </Show>
    </Modal>
  )
  //#endregion
}
