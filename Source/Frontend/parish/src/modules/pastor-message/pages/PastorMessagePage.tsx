import { useMemo, useState } from 'react'
import { Save } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormRichTextEditor, FormSection } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { usePastorMessage, useSavePastorMessage } from '../hooks/usePastorMessage'
import type { PastorMessageFormValues } from '../types/PastorMessage.types'
import { toPastorMessageFormValues } from '../utils/pastorMessageUtils'
import { pastorMessageSchema } from '../validators/PastorMessage.validator'

const PAGE_TITLE = 'Pastor Message'

/** Pastor Message (legacy `pastor-message`): the one current "Message From The Pastor" of the parish, rich text (sanitised by the API, P56), saved over the previous one. */
export default function PastorMessagePage() {
  //#region Hooks
  const access = useFeatureAccess('/pastor-message')
  const message = usePastorMessage()
  const save = useSavePastorMessage()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (message.data ? toPastorMessageFormValues(message.data) : undefined), [message.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<PastorMessageFormValues>({
    resolver: zodResolver(pastorMessageSchema),
    defaultValues: toPastorMessageFormValues(undefined),
    values,
  })
  //#endregion

  //#region Handlers
  const handleValid = async (v: PastorMessageFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(v.message.trim()))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<PastorMessageFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (message.isLoading) return <PageSpinner />
  if (message.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(message.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description={message.data?.changedAt ? `Last changed ${formatDateTime(message.data.changedAt)}` : undefined} />
      <Form id="formPastorMessage" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionPastorMessage" title="Message From The Pastor">
          <FormRichTextEditor control={control} id="txtaPastorMessage" name="message" label="Message" required autoFocus placeholder="Enter message" minHeight={300} disabled={!access.canWrite} />
        </FormSection>
        <Show when={access.canWrite}>
          <FormActions>
            <Button startIcon={<Icon as={Save} />} id="btnSavePastorMessage" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </FormActions>
        </Show>
      </Form>
    </Stack>
  )
  //#endregion
}