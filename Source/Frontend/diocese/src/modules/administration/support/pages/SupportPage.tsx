import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Send, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSendSupportMessage } from '../hooks/useSupport'
import type { SupportMessageFormValues } from '../types/Support.types'
import { SUPPORT_PATHS, SUPPORT_TITLE, emptySupportMessage, toSupportMessageInput } from '../utils/supportUtils'
import { SUPPORT_FIELD_LIMITS, supportMessageSchema } from '../validators/Support.validator'

/**
 * Send a message to OptionC support (legacy `/send-secure-message`; menu feature 57). The person writes the subject and the message only:
 * the legacy API sends it to the support address with the signed-in user's own e-mail as copy, so there is no recipient, copy, name,
 * e-mail or phone field to fill (the legacy page let the person type any copy address). Nothing is stored; the toast shows the API's answer.
 */
export default function SupportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(SUPPORT_PATHS.support)
  const send = useSendSupportMessage()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<SupportMessageFormValues>({
    resolver: zodResolver(supportMessageSchema),
    defaultValues: emptySupportMessage(),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: SupportMessageFormValues) => {
    setFormError(undefined)
    try {
      notify.result(SUPPORT_TITLE, await send.mutateAsync(toSupportMessageInput(values)))
      reset(emptySupportMessage())
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<SupportMessageFormValues>) => {
    notify.error(SUPPORT_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={SUPPORT_TITLE} />
      <Form id="formSupportMessage" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={SUPPORT_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionYourMessage" title="Your Message" description="Your message goes to OptionC support, and a copy is sent to your own e-mail address.">
          <FormGrid cols={1}>
            <FormTextField id="txtSupportSubject" control={control} name="subject" label="Subject" required autoFocus placeholder="Enter subject" maxLength={SUPPORT_FIELD_LIMITS.subject} />
            <FormTextarea id="txtaSupportMessage" control={control} name="message" label="Message" required placeholder="Enter message" rows={6} maxLength={SUPPORT_FIELD_LIMITS.message} showCount />
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Send} />} id="btnSendSupportMessage" type="submit" variant="primary" loading={isSubmitting}>Send</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelSupportMessage" variant="outline" onClick={() => { void navigate(SUPPORT_PATHS.home) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
