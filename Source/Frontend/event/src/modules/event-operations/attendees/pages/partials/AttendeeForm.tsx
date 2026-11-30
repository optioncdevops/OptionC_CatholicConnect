import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormNativeSelect, FormRequiredNote, FormSection, FormTextField } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useCreateAttendee, useUpdateAttendee } from '../../hooks/useAttendees'
import type { AttendeeDetail, AttendeeFormValues } from '../../types/Attendee.types'
import { attendeeListPath, toFormValues, toInput, toTicketOptions } from '../../utils/attendeeUtils'
import { ATTENDEE_FIELD_LIMITS, attendeeSchema } from '../../validators/Attendee.validator'
import { AttendeeQuestionField } from './AttendeeQuestionField'

export interface AttendeeFormProps {
  eventId: number
  /** The answer of `GetAttendeeById`: the attendee (null for an add), the questions and the tickets of the event. */
  detail: AttendeeDetail
  /** False for a Read Only role or a Completed event: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The attendee form, one for an add and an edit: the ticket (chosen on an add, fixed afterwards), the names, the optional e-mail and the answers
 * to the registration questions of the event, each by its type. A saved attendee returns to the list. The API checks every rule again.
 */
export function AttendeeForm({ eventId, detail, canChange, pageTitle }: AttendeeFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateAttendee()
  const update = useUpdateAttendee()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const { attendee, questions } = detail
  const isNew = attendee === null
  //#endregion

  //#region Form
  const schema = useMemo(() => attendeeSchema(questions, isNew), [questions, isNew])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<AttendeeFormValues>({
    resolver: zodResolver(schema),
    defaultValues: toFormValues(detail),
  })
  //#endregion

  //#region Functions
  const goToList = () => { void navigate(attendeeListPath(eventId)) }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Handlers
  const onValid = async (values: AttendeeFormValues) => {
    setFormError(undefined)
    try {
      const input = toInput(values, questions, isNew)
      if (attendee) notify.result(pageTitle, await update.mutateAsync({ eventId, id: attendee.id, input }))
      else notify.result(pageTitle, await create.mutateAsync({ eventId, input }))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<AttendeeFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formAttendee" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtAttendeeRequiredNote" />
      <FormSection id="sectionAttendee" title="Attendee">
        <FormGrid cols={4}>
          <FormNativeSelect control={control} id="ddlAttendeeTicket" name="ticketId" label="Ticket" required autoFocus={isNew} placeholder="Select ticket" options={toTicketOptions(detail.tickets)} disabled={!canChange || !isNew} />
          <FormTextField control={control} id="txtAttendeeFirstName" name="firstName" label="First Name" required autoFocus={!isNew} placeholder="Enter first name" maxLength={ATTENDEE_FIELD_LIMITS.firstName} disabled={!canChange} />
          <FormTextField control={control} id="txtAttendeeLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={ATTENDEE_FIELD_LIMITS.lastName} disabled={!canChange} />
          <FormTextField control={control} id="txtAttendeeEmail" name="email" label="Email" type="email" placeholder="Enter email" maxLength={ATTENDEE_FIELD_LIMITS.email} disabled={!canChange} />
        </FormGrid>
      </FormSection>

      <Show when={questions.length > 0}>
        <FormSection id="sectionAttendeeQuestions" title="Registration Questions">
          <FormGrid>
            {questions.map((question, index) => (
              <AttendeeQuestionField key={question.id} control={control} question={question} index={index} canChange={canChange} />
            ))}
          </FormGrid>
        </FormSection>
      </Show>

      <FormActions>
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveAttendee" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelAttendee" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardAttendee" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}
