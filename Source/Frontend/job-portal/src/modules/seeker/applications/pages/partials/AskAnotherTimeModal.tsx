import { useState } from 'react'
import { CalendarClock, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextarea } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAskAnotherTime } from '../../hooks/useApplications'
import type { AnotherTimeFormValues, SeekerInterviewView } from '../../types/Application.types'
import { EMPTY_ANOTHER_TIME, isConflict, toAnotherTimeInput } from '../../utils/applicationUtils'
import { HIRING_HINTS, HIRING_LIMITS, anotherTimeSchema } from '../../validators/Application.validator'

export interface AskAnotherTimeModalProps {
  /** The interview to answer; null keeps the dialog closed. */
  interview: SeekerInterviewView | null
  pageTitle: string
  onClose: () => void
}

interface AskAnotherTimeFormProps extends Omit<AskAnotherTimeModalProps, 'interview'> {
  interviewId: number
}

/** The note with the times that suit the seeker (1 to 500 characters). A refused answer stays in the dialog with the API's message. */
function AskAnotherTimeForm({ interviewId, pageTitle, onClose }: AskAnotherTimeFormProps) {
  //#region Hooks
  const ask = useAskAnotherTime()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<AnotherTimeFormValues>({ resolver: zodResolver(anotherTimeSchema), defaultValues: EMPTY_ANOTHER_TIME })
  //#endregion

  //#region Handlers
  const onValid = async (values: AnotherTimeFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await ask.mutateAsync(toAnotherTimeInput(interviewId, values)))
      onClose()
    } catch (e) {
      if (isConflict(e)) {
        notify.failure(pageTitle, e)
        onClose()
        return
      }
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<AnotherTimeFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formAskAnotherTime" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <FormTextarea control={control} id="txtaAskAnotherTimeNote" name="note" label="Times That Suit Me" hint={HIRING_HINTS.anotherTime} rows={4} maxLength={HIRING_LIMITS.answerNote} showCount required
        placeholder="Enter times that suit me" />
      <FormRequiredNote id="txtAskAnotherTimeRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={CalendarClock} />} id="btnConfirmAskAnotherTime" type="submit" variant="primary" loading={isSubmitting}>Send</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelAskAnotherTime" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Ask For Another Time": the seeker's answer to a proposed interview, with the times that suit them. Used only by the application details. */
export function AskAnotherTimeModal({ interview, pageTitle, onClose }: AskAnotherTimeModalProps) {
  //#region Render
  return (
    <Modal id="dlgAskAnotherTime" open={interview !== null} onClose={onClose} title="Ask For Another Time" description={interview?.title}>
      {interview ? <AskAnotherTimeForm key={interview.id} interviewId={interview.id} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
