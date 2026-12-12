import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Fact, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { formatInteger } from '@app/utilities/numberFormat'
import { useAIFaq, useCreateAIFaq, useUpdateAIFaq } from '../hooks/useAIFaq'
import type { AIFaqFormValues } from '../types/AIFaq.types'
import {
  AI_FAQ_LANGUAGE_OPTIONS, AI_FAQ_PATHS, AI_FAQ_PORTAL_OPTIONS, AI_FAQ_STATUS_TONES, aiFaqIdFromState, aiFaqPortalLabel, aiFaqStatusLabel, emptyAIFaq, toCreateInput, toFormValues, toUpdateInput,
} from '../utils/aiFaqUtils'
import { AI_FAQ_FIELD_LIMITS, aiFaqSchema } from '../validators/AIFaq.validator'
import { AIFaqPhrasesField } from './partials/AIFaqPhrasesField'

/**
 * Add (`/add-ai-faq`) and edit (`/edit-ai-faq`, the id in `location.state`) a FAQ entry. The portal is chosen on an add and shown read-only on an edit (it never changes). A new entry is saved as a
 * Draft; activating it is a row action of the list. A refused save (a duplicate question or phrase, or an answer the safety rules of the chat refuse) shows the API's message in the form error. A
 * person with the Read Only right sees the entry and has no Save.
 */
export default function AIFaqFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { pathname, state: routeState } = useLocation()
  const isEdit = pathname === AI_FAQ_PATHS.edit
  const id = isEdit ? aiFaqIdFromState(routeState) : undefined
  const access = useFeatureAccess(AI_FAQ_PATHS.list)
  const existing = useAIFaq(id)
  const create = useCreateAIFaq()
  const update = useUpdateAIFaq()
  //#endregion

  //#region States
  const pageTitle = isEdit ? 'Edit AI FAQ' : 'Add AI FAQ'
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => aiFaqSchema(isEdit), [isEdit])
  const values = useMemo(() => (existing.data ? toFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<AIFaqFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyAIFaq(),
    values,
  })
  //#endregion

  //#region Handlers
  const handleValid = async (formValues: AIFaqFormValues) => {
    setFormError(undefined)
    try {
      if (isEdit) {
        if (id === undefined) return
        notify.result(pageTitle, await update.mutateAsync(toUpdateInput(id, formValues)))
      } else {
        notify.result(pageTitle, await create.mutateAsync(toCreateInput(formValues)))
      }
      void navigate(AI_FAQ_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AIFaqFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(AI_FAQ_PATHS.list) }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={AI_FAQ_PATHS.list} replace />
  if (!isEdit && !access.canWrite) return <Navigate to={AI_FAQ_PATHS.list} replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Show when={existing.data?.needsReview}>
        <Alert tone="warning" title="Needs Review">The knowledge of the portal changed since this entry was last reviewed. Check the answer against the current pages, then save to confirm it.</Alert>
      </Show>
      <Form id="formAIFaq" readOnly={!access.canWrite} onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionAIFaqAnswer" title="Question And Answer">
          <FormGrid cols={3}>
            <FormSpan>
              <FormTextField id="txtAIFaqQuestion" control={control} name="questionText" label="Question" required autoFocus placeholder="Enter question" maxLength={AI_FAQ_FIELD_LIMITS.question} autoComplete="off" hint="The question as a person asks it. The chat also matches the phrasings below." />
            </FormSpan>
            <FormSpan>
              <FormTextarea id="txtaAIFaqAnswer" control={control} name="answerText" label="Answer" required rows={8} placeholder="Enter answer" maxLength={AI_FAQ_FIELD_LIMITS.answer} showCount hint="Shown to the person exactly as written. It is checked with the same safety rules as a model answer." />
            </FormSpan>
            <FormTextField
              id="txtAIFaqEstimatedTokens"
              control={control}
              name="estimatedTokensSaved"
              label="Estimated Tokens Saved"
              type="number"
              min={0}
              max={AI_FAQ_FIELD_LIMITS.estimatedTokensMax}
              step={1}
              placeholder="Enter estimated tokens saved"
              hint="About what the model would use to answer this question. It is counted each time the entry answers."
            />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionAIFaqScope" title="Where It Applies" description="An entry answers only in its portal and language. Leave the page empty to answer on every page.">
          <FormGrid cols={3}>
            <Show
              when={isEdit}
              fallback={<FormSelect id="ddlAIFaqPortal" control={control} name="portalCode" label="Portal" required clearable={false} searchable={false} placeholder="Select portal" options={[...AI_FAQ_PORTAL_OPTIONS]} />}
            >
              <Fact id="txtAIFaqPortalFixed" label="Portal" value={existing.data ? aiFaqPortalLabel(existing.data.portalCode) : undefined} />
            </Show>
            <FormTextField id="txtAIFaqPage" control={control} name="routePath" label="Page" placeholder="Enter page" maxLength={AI_FAQ_FIELD_LIMITS.routePath} autoComplete="off" hint="A page route that starts with /, for example /families. Leave empty for every page." />
            <FormSelect id="ddlAIFaqLanguage" control={control} name="language" label="Language" required clearable={false} searchable={false} placeholder="Select language" options={[...AI_FAQ_LANGUAGE_OPTIONS]} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionAIFaqPhrases" title="Other Phrasings" description={`Other ways people ask the same question; the chat answers any of them from this entry. At most ${String(AI_FAQ_FIELD_LIMITS.phrases)}, each up to ${String(AI_FAQ_FIELD_LIMITS.phrase)} characters.`}>
          <AIFaqPhrasesField control={control} canEdit={access.canWrite} />
        </FormSection>

        <Show when={isEdit && existing.data}>
          <FormSection id="sectionAIFaqUsage" title="Usage">
            <FormGrid cols={3}>
              <Fact id="txtAIFaqStatus" label="Status" value={existing.data ? <Badge tone={AI_FAQ_STATUS_TONES[existing.data.status] ?? 'neutral'} dot>{aiFaqStatusLabel(existing.data.status)}</Badge> : undefined} />
              <Fact id="txtAIFaqHits" label="Hits" value={formatInteger(existing.data?.hitCount)} />
              <Fact id="txtAIFaqTokensSaved" label="Tokens Saved" value={formatInteger(existing.data?.savedTokensTotal)} />
              <Fact id="txtAIFaqLastUsed" label="Last Used" value={formatUtcDateTime(existing.data?.lastHitAt)} />
              <Fact id="txtAIFaqUpdated" label="Updated" value={formatUtcDateTime(existing.data?.updatedAt)} />
              <Fact id="txtAIFaqCreated" label="Created" value={formatUtcDateTime(existing.data?.createdAt)} />
            </FormGrid>
          </FormSection>
        </Show>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveAIFaq" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelAIFaq" variant="outline" onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
