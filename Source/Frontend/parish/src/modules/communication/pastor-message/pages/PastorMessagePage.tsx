import { useMemo, useState } from 'react'
import { Save } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormRichTextEditor, FormSection } from '@app/components/formControls'
import { PageHeader, PagePanel, Stack } from '@app/components/layout'
import { PortalCard, SplitColumns } from '@app/components/portal'
import { Alert, Button, Icon, PageSpinner, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { usePastorMessage, useSavePastorMessage } from '../hooks/usePastorMessage'
import type { PastorMessageFormValues } from '../types/PastorMessage.types'
import { toPastorMessageFormValues } from '../utils/pastorMessageUtils'
import { pastorMessageSchema } from '../validators/PastorMessage.validator'
import { PastorLetter } from './partials/PastorLetter'

const PAGE_TITLE = 'Pastor Message'

/** Pastor Message (legacy `pastor-message`): the one current "Message From The Pastor" of the parish, rich text (sanitised by the API, P56), saved over the previous one. */
export default function PastorMessagePage() {
  //#region Hooks
  const access = useFeatureAccess('/pastor-message')
  const message = usePastorMessage()
  const save = useSavePastorMessage()
  const parishName = useSession((state) => state.user?.parishName)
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
  const draft = useWatch({ control, name: 'message' })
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

  // A reader (no write right) sees the message as a letter, the way members read it, not a disabled editor.
  if (!access.canWrite) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
        <PagePanel>
          <PortalCard id="cardPastorMessage">
            <PastorLetter message={message.data?.message ?? ''} changedAt={message.data?.changedAt} parishName={parishName} emptyDescription="The parish priest has not written a message." />
          </PortalCard>
        </PagePanel>
      </Stack>
    )
  }

  // A writer edits on the left and sees the letter members will read on the right, as it is typed.
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formPastorMessage" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionPastorMessage">
          <SplitColumns
            id="gridPastorMessage"
            left={<FormRichTextEditor control={control} id="txtaPastorMessage" name="message" label="Message" required autoFocus placeholder="Enter message" minHeight={300} />}
            right={(
              <SecondaryCard id="cardPastorMessagePreview" title="How Members See It" description="Updates as you type">
                <PastorLetter message={draft} changedAt={message.data?.changedAt} parishName={parishName} emptyDescription="Your message will appear here as you type." />
              </SecondaryCard>
            )}
          />
        </FormSection>
        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSavePastorMessage" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
