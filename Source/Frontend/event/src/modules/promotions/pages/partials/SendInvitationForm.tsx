import { useState, type ReactNode } from 'react'
import { Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { Show, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useSendInvitation } from '../../hooks/usePromotions'
import type { InvitationFormValues } from '../../types/Promotion.types'
import { emptyInvitation, toInvitationInput } from '../../utils/promotionUtils'
import { INVITATION_FIELD_LIMITS, invalidRecipients, invitationSchema, splitRecipients } from '../../validators/Promotion.validator'

export interface SendInvitationFormProps {
  eventId: number
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  /** An information or error note drawn inside the first section, above the fields. */
  note?: ReactNode
  /** The body of the Already Invited section, drawn in the same panel between the form fields and the Send and Cancel footer. */
  history?: ReactNode
}

/**
 * The Send Invitation form: the subject, the message (plain text; the API adds the link of the event) and up to 50 recipient addresses separated by
 * commas or new lines. A send saves the invitation, the API's message says whether the mails went out, and the form empties. The API refuses an
 * address already invited to the event.
 */
export function SendInvitationForm({ eventId, pageTitle, note, history }: SendInvitationFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const send = useSendInvitation()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<InvitationFormValues>({
    resolver: zodResolver(invitationSchema),
    defaultValues: emptyInvitation(),
  })
  const recipientsText = useWatch({ control, name: 'recipients' })
  const goToList = () => { void navigate('/events') }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Functions
  const recipientCount = splitRecipients(recipientsText).length
  const invalidCount = invalidRecipients(recipientsText).length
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
    <Form id="formSendInvitation" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} flat note={note}>
      <FormRequiredNote id="txtInvitationRequiredNote" />
      <FormSection id="sectionInvitations" title="Send Invitations">
        <FormGrid cols={2}>
          <FormSpan>
            <FormTextField control={control} id="txtInvitationSubject" name="subject" label="Subject" required autoFocus placeholder="Enter subject" maxLength={INVITATION_FIELD_LIMITS.subject} autoComplete="off" />
          </FormSpan>
          <FormTextarea control={control} id="txtaInvitationMessage" name="message" label="Message" placeholder="Enter message" maxLength={INVITATION_FIELD_LIMITS.message} showCount rows={3} />
          <FormTextarea
            control={control}
            id="txtaInvitationRecipients"
            name="recipients"
            label="Recipients"
            required
            placeholder="Enter email addresses separated by commas"
            maxLength={INVITATION_FIELD_LIMITS.recipientsText}
            rows={3}
          />
          <FormSpan>
          <Show when={recipientCount > 0}>
            <Text id="txtInvitationRecipientCount" size="sm" tone={invalidCount > 0 ? 'danger' : 'muted'}>
              {invalidCount > 0
                ? `${String(recipientCount)} recipients, ${String(invalidCount)} not a valid email address.`
                : `${String(recipientCount)} recipients.`}
            </Text>
          </Show>
          </FormSpan>
        </FormGrid>
      </FormSection>
      {history && <FormSection id="sectionInvitationHistory" title="Already Invited">{history}</FormSection>}
      <FormActions>
        <Button startIcon={<Icon as={Send} />} id="btnSendInvitation" type="submit" variant="primary" loading={isSubmitting}>Send</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelInvitation" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardInvitation" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}
