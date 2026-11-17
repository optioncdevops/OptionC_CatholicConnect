import { useState } from 'react'
import { Send, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormTextField, FormTextarea } from '@app/components/form'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSendInvitation } from '../../hooks/usePromotions'
import type { InvitationFormValues } from '../../types/Promotion.types'
import { emptyInvitation, toInvitationInput } from '../../utils/promotionUtils'
import { INVITATION_FIELD_LIMITS, invitationSchema } from '../../validators/Promotion.validator'

export interface SendInvitationFormProps {
  eventId: number
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The Send Invitation form: the subject, the message (plain text; the API adds the link of the event) and up to 50 recipient addresses separated by
 * commas or new lines. A send saves the invitation, the API's message says whether the mails went out, and the form empties. The API refuses an
 * address already invited to the event.
 */
export function SendInvitationForm({ eventId, pageTitle }: SendInvitationFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const send = useSendInvitation()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<InvitationFormValues>({
    resolver: zodResolver(invitationSchema),
    defaultValues: emptyInvitation(),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: InvitationFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await send.mutateAsync({ eventId, input: toInvitationInput(values) }))
      reset(emptyInvitation())
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<InvitationFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formSendInvitation" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtInvitationRequiredNote" placement="inline" />
      <FormSection id="sectionInvitation" title="Invitation">
        <FormGrid cols={1}>
          <FormTextField control={control} id="txtInvitationSubject" name="subject" label="Subject" required autoFocus placeholder="Enter subject" maxLength={INVITATION_FIELD_LIMITS.subject} autoComplete="off" />
          <FormTextarea control={control} id="txtaInvitationMessage" name="message" label="Message" placeholder="Enter message" hint="Plain text. The link of the event is added to the mail." maxLength={INVITATION_FIELD_LIMITS.message} showCount rows={5} />
          <FormTextarea
            control={control}
            id="txtaInvitationRecipients"
            name="recipients"
            label="Recipients"
            required
            placeholder="Enter email addresses separated by commas"
            hint={`Up to ${String(INVITATION_FIELD_LIMITS.recipientsMax)} addresses, separated by commas or new lines.`}
            maxLength={INVITATION_FIELD_LIMITS.recipientsText}
            rows={3}
          />
        </FormGrid>
      </FormSection>
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Send} />} id="btnSendInvitation" type="submit" variant="primary" loading={isSubmitting}>Send</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelInvitation" variant="outline" onClick={() => { void navigate('/events') }} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
