import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Send, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { Row, Stack, Text } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCommunicationAction, useMessageRecipients } from '../../hooks/useCommunicationCenter'
import { communicationCenterService } from '../../services/communicationCenterService'
import type { MessageRecipientPreset, NewMessageFormValues } from '../../types/CommunicationCenter.types'
import { messageRecipientOptions, newMessageDefaults, presetRecipientOptions, toRecipientUserId } from '../../utils/communicationCenterUtils'
import { COMMUNICATION_FIELD_LIMITS, newMessageSchema } from '../../validators/CommunicationCenter.validator'

/**
 * The New Message pane of the inbox (in place of the conversation): To, Subject and Message; Send starts the conversation and opens it. With a `preset`
 * (a person chosen in the Community Directory) the To field shows only that person and cannot be changed; a preset without a person only fills the Subject.
 */
export default function NewMessagePanel({ pageTitle, preset, onCancel, onStarted }: { pageTitle: string; preset: MessageRecipientPreset | null; onCancel: () => void; onStarted: (id: number) => void }) {
  //#region Hooks
  const start = useCommunicationAction(communicationCenterService.startConversation)
  const recipients = useMessageRecipients()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  /** The chosen person New Message is locked to, or null when the To field is open. */
  const personPreset = preset?.userId != null ? preset : null
  const toPerson = personPreset !== null

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<NewMessageFormValues>({ resolver: zodResolver(newMessageSchema), defaultValues: newMessageDefaults(preset) })
  //#endregion

  //#region Handlers
  const handleValid = async (values: NewMessageFormValues) => {
    setFormError(undefined)
    try {
      const result = await start.mutateAsync({ subject: values.subject.trim(), body: values.message.trim(), recipientUserId: toRecipientUserId(values.to) })
      notify.result(pageTitle, result)
      onStarted(result.data)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<NewMessageFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Stack gap={1}>
        <Text weight="semibold" size="lg">New Message</Text>
        <Text size="sm" tone="muted">{toPerson ? 'Write to a person of the parish directory' : 'Choose who should receive it'}</Text>
      </Stack>
      <Form id="formNewMessage" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormSelect control={control} id="ddlMessageTo" name="to" label="To" required disabled={toPerson} clearable={!toPerson} options={personPreset ? presetRecipientOptions(personPreset) : messageRecipientOptions(recipients.data ?? [])} />
        <FormTextField control={control} id="txtSubject" name="subject" label="Subject" required autoFocus placeholder="Enter subject" maxLength={COMMUNICATION_FIELD_LIMITS.subject} />
        <FormTextarea control={control} id="txtaMessage" name="message" label="Message" required placeholder="Enter message" rows={8} maxLength={COMMUNICATION_FIELD_LIMITS.message} showCount />
        <Row justify="end" gap={2}>
          <Button id="btnCancelMessage" variant="outline" startIcon={<Icon as={X} />} onClick={onCancel} disabled={isSubmitting}>Cancel</Button>
          <Button id="btnSendMessage" type="submit" startIcon={<Icon as={Send} />} loading={isSubmitting}>Send</Button>
        </Row>
      </Form>
    </Stack>
  )
  //#endregion
}
