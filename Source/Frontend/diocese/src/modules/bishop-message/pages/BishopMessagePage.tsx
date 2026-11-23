import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormRichTextEditor, FormSection } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrimaryCard, RichTextView } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useBishopMessage, useSaveBishopMessage } from '../hooks/useBishopMessage'
import type { BishopMessageFormValues } from '../types/BishopMessage.types'
import { BISHOP_MESSAGE_PATH, BISHOP_MESSAGE_TITLE, toBishopMessageFormValues, toBishopMessageInput } from '../utils/bishopMessageUtils'
import { bishopMessageSchema } from '../validators/BishopMessage.validator'

/**
 * The Bishop's Message (legacy `bishop-message`): the one current message of the diocese as formatted text (the shared rich-text editor; the API keeps only its allow-listed tags). A Read/Write user edits and saves it; a Read Only user sees the text and no Save.
 * Cancel puts back the saved text.
 */
export default function BishopMessagePage() {
  //#region Hooks
  const access = useFeatureAccess(BISHOP_MESSAGE_PATH)
  const current = useBishopMessage()
  const save = useSaveBishopMessage()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isDirty, isSubmitting } } = useForm<BishopMessageFormValues>({
    resolver: zodResolver(bishopMessageSchema),
    defaultValues: { message: '' },
    values: current.data ? toBishopMessageFormValues(current.data) : undefined,
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: BishopMessageFormValues) => {
    setFormError(undefined)
    try {
      notify.result(BISHOP_MESSAGE_TITLE, await save.mutateAsync(toBishopMessageInput(values)))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<BishopMessageFormValues>) => {
    notify.error(BISHOP_MESSAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const handleCancel = () => {
    setFormError(undefined)
    reset(current.data ? toBishopMessageFormValues(current.data) : { message: '' })
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (current.isLoading) return <PageSpinner />
  if (current.error) return <Alert tone="danger" title={BISHOP_MESSAGE_TITLE}>{errorMessage(current.error)}</Alert>

  if (!access.canWrite) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={BISHOP_MESSAGE_TITLE} />
        <PrimaryCard title="Message To The Diocese">
          <RichTextView id="txtBishopMessage" value={current.data?.message} emptyText="No message has been posted yet." />
        </PrimaryCard>
      </Stack>
    )
  }

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={BISHOP_MESSAGE_TITLE} />
      <Form id="formBishopMessage" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={BISHOP_MESSAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <Show when={access.canWrite}>
          <FormRequiredNote id="txtRequiredNote" />
        </Show>
        <FormSection id="sectionBishopMessage" title="Message To The Diocese">
          <FormRichTextEditor id="txtaBishopMessage" control={control} name="message" label="Message" required={access.canWrite} autoFocus placeholder="Enter message" minHeight={300} disabled={!access.canWrite} />
        </FormSection>

        <Show when={access.canWrite}>
          <FormActions>
            <Button startIcon={<Icon as={Save} />} id="btnSaveBishopMessage" type="submit" variant="primary" loading={save.isPending}>Save</Button>
            <Button startIcon={<Icon as={X} />} id="btnCancelBishopMessage" variant="outline" onClick={handleCancel}>Cancel</Button>
          </FormActions>
        </Show>
      </Form>
    </Stack>
  )
  //#endregion
}
