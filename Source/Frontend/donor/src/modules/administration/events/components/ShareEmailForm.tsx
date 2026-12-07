import { useState } from 'react'
import { Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote } from '@app/components/form'
import { FormTagInput, FormTextarea } from '@app/components/formControls'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useShareByEmail } from '../hooks/useDonorEvents'
import type { ShareEmailFormValues } from '../types/DonorEvent.types'
import { emptyShareEmail, toShareEmailInput } from '../utils/donorEventUtils'
import { EVENT_SHARE_LIMITS, shareEmailSchema } from '../validators/EventShare.validator'

interface ShareEmailFormProps {
  eventId: number
  pageTitle: string
  /** The part of the control ids that names the use (`Share` on the cards, `Invite` on the Admin list): `txtShareEmails`, `btnSendInvite`. */
  idPart: string
  /** Closes the dialog after a send or on Cancel. */
  onClose: () => void
}

/**
 * The e-mail share of an event (the card's Share by e-mail, and Invite Donors of the Admin): 1 to 10 addresses and a content of 1 to 100
 * characters. The server creates one link per address; mail is off, so its message says that no e-mail was sent.
 */
export function ShareEmailForm({ eventId, pageTitle, idPart, onClose }: ShareEmailFormProps) {
  //#region Hooks
  const share = useShareByEmail()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<ShareEmailFormValues>({ resolver: zodResolver(shareEmailSchema), defaultValues: emptyShareEmail() })
  //#endregion

  //#region Handlers
  const handleValid = async (values: ShareEmailFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await share.mutateAsync(toShareEmailInput(eventId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ShareEmailFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id={`form${idPart}Email`} onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id={`txt${idPart}RequiredNote`} placement="inline" />
      <FormTagInput id={`txt${idPart}Emails`} control={control} name="emails" label="Email" required placeholder="Enter email and press Enter" maxTags={EVENT_SHARE_LIMITS.emailsMax} hint="Press Enter or comma after each email address." />
      <FormTextarea id={`txta${idPart}Content`} control={control} name="content" label="Content" required placeholder="Enter content" maxLength={EVENT_SHARE_LIMITS.content} />
      <FormActions variant="inline">
        <Button id={`btnSend${idPart}`} type="submit" variant="primary" startIcon={<Icon as={Send} />} loading={isSubmitting}>Send</Button>
        <Button id={`btnCancel${idPart}`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
