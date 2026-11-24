import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import {
  Form, FormActions, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormTextarea,
} from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateNewsletter, useNewsletterItem, useNewsletterOptions, useUpdateNewsletter } from '../hooks/useNewsletter'
import type { NewsletterFormValues } from '../types/Newsletter.types'
import {
  NEWSLETTERS_PATH, emptyNewsletter, issueFileOf, lookupOptions, newsletterIdFromState, toNewsletterFormValues, toNewsletterInput, toNewsletterUpdateInput,
} from '../utils/newsletterUtils'
import { NEWSLETTER_FIELD_LIMITS, NEWSLETTER_SOURCE_TYPE, NEWSLETTER_SOURCE_TYPE_OPTIONS, NEWSLETTER_STATUS_OPTIONS, newsletterSchema } from '../validators/Newsletter.validator'
import { NewsletterCoverCard } from './partials/NewsletterCoverCard'
import { NewsletterIssueFileCard } from './partials/NewsletterIssueFileCard'

const PAGE_TITLE = 'Newsletter'

/**
 * Add (`/add-newsletter`) and edit (`/edit-newsletter`, the id in `location.state`) a newsletter of the diocese. The first save switches the page to edit mode with the
 * new id, where the cover and the issue file are sent. Only a newsletter the API marks `isEditable` can be changed.
 */
export default function NewsletterFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === '/edit-newsletter'
  const id = isEdit ? newsletterIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to={NEWSLETTERS_PATH} replace />
  return <NewsletterForm key={`${pathname}-${String(id ?? 0)}`} id={id} />
}

/**
 * The form of one newsletter: Title, Publication, Issue Period, Issue Date, Short Description, Source Type (File or External Link; the link field only for External
 * Link), Current Issue, Status, Publish At, Expires At, Featured and the audience (All Parishes or the chosen Parishes, and the Roles; none means every user). Keyed
 * by the newsletter, so another starts fresh.
 */
function NewsletterForm({ id }: { id: number | undefined }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(NEWSLETTERS_PATH)
  const options = useNewsletterOptions()
  const existing = useNewsletterItem(id)
  const create = useCreateNewsletter()
  const update = useUpdateNewsletter()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toNewsletterFormValues(existing.data) : undefined), [existing.data])
  // An upload of the cover or the issue file refetches the newsletter; `keepDirtyValues` keeps what was typed and not saved yet.
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<NewsletterFormValues>({ resolver: zodResolver(newsletterSchema), defaultValues: emptyNewsletter(), values, resetOptions: { keepDirtyValues: true } })
  const sourceType = useWatch({ control, name: 'sourceType' })
  const allParishes = useWatch({ control, name: 'allParishes' })
  const publications = useMemo(() => lookupOptions(options.data?.publications ?? []), [options.data])
  const roles = useMemo(() => lookupOptions(options.data?.roles ?? []), [options.data])
  const parishes = useMemo(() => lookupOptions(options.data?.parishes ?? []), [options.data])
  const canWrite = access.canWrite && (id === undefined || existing.data?.item.isEditable === true)
  //#endregion

  //#region Functions
  const goToList = () => { void navigate(NEWSLETTERS_PATH) }
  //#endregion

  //#region Handlers
  const handleValid = async (v: NewsletterFormValues) => {
    setFormError(undefined)
    try {
      if (id === undefined) {
        const result = await create.mutateAsync(toNewsletterInput(v))
        notify.result(PAGE_TITLE, result)
        if (typeof result.data === 'number') void navigate('/edit-newsletter', { state: { id: result.data }, replace: true })
        else goToList()
        return
      }
      notify.result(PAGE_TITLE, await update.mutateAsync(toNewsletterUpdateInput(id, v)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<NewsletterFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (options.isLoading || (id !== undefined && existing.isLoading)) return <PageSpinner />
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  const detail = existing.data
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={id !== undefined && !canWrite}>
        <Alert tone="info" title={PAGE_TITLE}>This newsletter is read only for you.</Alert>
      </Show>
      <Form id="formNewsletter" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionNewsletter" title="Newsletter">
          <FormGrid cols={2}>
            <FormTextField control={control} id="txtNewsletterTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={NEWSLETTER_FIELD_LIMITS.title} disabled={!canWrite} />
            <FormSelect control={control} id="ddlNewsletterPublication" name="publicationId" label="Publication" required placeholder="Select publication" options={publications} disabled={!canWrite} />
            <FormTextField control={control} id="txtNewsletterIssuePeriod" name="issuePeriod" label="Issue Period" placeholder="Enter issue period" hint="For example: Summer/Fall 2026 or Week of Nov 23." maxLength={NEWSLETTER_FIELD_LIMITS.issuePeriod} disabled={!canWrite} />
            <FormTextField control={control} id="dtpNewsletterIssueDate" name="issueDate" label="Issue Date" type="date" required placeholder="Select issue date" disabled={!canWrite} />
            <FormSpan>
              <FormTextarea control={control} id="txtaNewsletterShortDescription" name="shortDescription" label="Short Description" placeholder="Enter short description" rows={3} maxLength={NEWSLETTER_FIELD_LIMITS.shortDescription} showCount disabled={!canWrite} />
            </FormSpan>
            <FormRadioGroup control={control} id="rdoNewsletterSourceType" name="sourceType" legend="Source Type" options={NEWSLETTER_SOURCE_TYPE_OPTIONS} inline required disabled={!canWrite} />
            <Show when={sourceType === NEWSLETTER_SOURCE_TYPE.link}>
              <FormTextField control={control} id="txtNewsletterExternalUrl" name="externalUrl" label="External Link" type="url" required placeholder="Enter external link" maxLength={NEWSLETTER_FIELD_LIMITS.url} disabled={!canWrite} />
            </Show>
            <FormSpan>
              <FormSwitch control={control} id="chkNewsletterCurrent" name="isCurrent" label="Current Issue" description="Show this issue as the current one of its publication; the previous current issue is cleared." disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionNewsletterPublishing" title="Publishing">
          <FormGrid cols={2}>
            <FormSelect control={control} id="ddlNewsletterStatus" name="status" label="Status" required placeholder="Select status" options={NEWSLETTER_STATUS_OPTIONS} searchable={false} clearable={false} disabled={!canWrite} />
            <FormSwitch control={control} id="chkNewsletterFeatured" name="isFeatured" label="Featured" description="Mark this newsletter as featured." disabled={!canWrite} />
            <FormTextField control={control} id="dtpNewsletterPublishAt" name="publishAt" label="Publish At" type="datetime-local" required placeholder="Select publish at" disabled={!canWrite} />
            <FormTextField control={control} id="dtpNewsletterExpiresAt" name="expiresAt" label="Expires At" type="datetime-local" placeholder="Select expires at" disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionNewsletterAudience" title="Audience">
          <FormGrid cols={2}>
            <FormSpan>
              <FormSwitch control={control} id="chkNewsletterAllParishes" name="allParishes" label="All Parishes" description="Show the newsletter in every parish of the diocese." disabled={!canWrite} />
            </FormSpan>
            <Show when={!allParishes}>
              <FormSpan>
                <FormMultiSelect control={control} id="ddlNewsletterParishes" name="parishIds" label="Parishes" required placeholder="Select parishes" options={parishes} disabled={!canWrite} />
              </FormSpan>
            </Show>
            <FormSpan>
              <FormMultiSelect control={control} id="ddlNewsletterRoles" name="roleIds" label="Roles" hint="Leave empty to show the newsletter to every user of the chosen parishes." placeholder="Select roles" options={roles} disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormActions variant={id === undefined ? 'bar' : 'inline'}>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveNewsletter" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelNewsletter" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={id === undefined && access.canWrite}>
        <Alert tone="info" title={PAGE_TITLE}>Save the newsletter first to add the cover and the newsletter file; a file newsletter can be published only after its file is uploaded.</Alert>
      </Show>
      {id !== undefined && detail
        ? (
            <>
              <NewsletterCoverCard newsletterId={id} hasCover={detail.item.hasCover} coverName={detail.item.coverOriginalName} canWrite={canWrite} pageTitle={PAGE_TITLE} />
              <Show when={sourceType === NEWSLETTER_SOURCE_TYPE.file}>
                <NewsletterIssueFileCard newsletterId={id} issueFile={issueFileOf(detail.files)} canWrite={canWrite} pageTitle={PAGE_TITLE} />
              </Show>
            </>
          )
        : null}
    </Stack>
  )
  //#endregion
}
