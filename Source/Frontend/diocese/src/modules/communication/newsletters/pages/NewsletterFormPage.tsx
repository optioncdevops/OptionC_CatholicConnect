import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage, type ApiResult } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import {
  Form, FormActions, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormTextarea, QuickAddButton, QuickAddModal,
} from '@app/components/formControls'
import { Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import {
  useCreateNewsletter, useCreateNewsletterPublication, useNewsletterItem, useNewsletterOptions, useUpdateNewsletter, useUploadNewsletterCover, useUploadNewsletterIssueFile,
} from '../hooks/useNewsletter'
import type { NewsletterFormValues } from '../types/Newsletter.types'
import {
  DATA_ACQUISITION_PATH, NEWSLETTERS_PATH, asDraftNewsletter, emptyNewsletter, issueFileOf, lookupOptions, newsletterIdFromState, toNewsletterFormValues, toNewsletterInput, toNewsletterUpdateInput,
} from '../utils/newsletterUtils'
import {
  NEWSLETTER_FIELD_LIMITS, NEWSLETTER_PUBLICATION_FIELD_LIMITS, NEWSLETTER_SOURCE_TYPE, NEWSLETTER_SOURCE_TYPE_OPTIONS, NEWSLETTER_STATUS, NEWSLETTER_STATUS_OPTIONS, NEWSLETTER_SUPPORT_LIST,
  isFileRequiredToPublish, newsletterPublicationSchema, newsletterSchema,
} from '../validators/Newsletter.validator'
import { NewsletterCoverCard } from './partials/NewsletterCoverCard'
import { NewsletterIssueFileCard } from './partials/NewsletterIssueFileCard'

const PAGE_TITLE = 'Newsletter'

/**
 * Add (`/add-newsletter`) and edit (`/edit-newsletter`, the id in `location.state`) a newsletter of the diocese. The cover and the issue file are chosen on the form
 * (add and edit) and sent after the save of the newsletter. Only a newsletter the API marks `isEditable` can be changed.
 */
export default function NewsletterFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === '/edit-newsletter'
  const id = isEdit ? newsletterIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to={NEWSLETTERS_PATH} replace />
  return <NewsletterForm key={`${pathname}-${String(id ?? 0)}`} id={id} />
}

/**
 * The form of one newsletter, four short fields to a row: Details (Title, Publication, Issue Period, Issue Date, Source Type, Current Issue, the External Link for an
 * External Link newsletter), Content (Short Description), Publishing (Status, Publish At, Expires At, Featured), Audience (All Parishes or the chosen Parishes, and the
 * Roles; none means every user) and Files (the Cover and, for a file newsletter, the Newsletter File). Save stores the newsletter and then sends the queued files, one
 * after the other; a Published File newsletter whose file is queued is saved as a Draft first and published once the file is stored (the server's rule). Keyed by the
 * newsletter, so another starts fresh.
 */
function NewsletterForm({ id }: { id: number | undefined }) {
  //#region Hooks
  const isEdit = id !== undefined
  const navigate = useNavigate()
  const access = useFeatureAccess(NEWSLETTERS_PATH)
  const supportAccess = useFeatureAccess(DATA_ACQUISITION_PATH)
  const options = useNewsletterOptions()
  const existing = useNewsletterItem(id)
  const create = useCreateNewsletter()
  const update = useUpdateNewsletter()
  const uploadCover = useUploadNewsletterCover()
  const uploadIssueFile = useUploadNewsletterIssueFile()
  const createPublication = useCreateNewsletterPublication()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [publicationAddOpen, setPublicationAddOpen] = useState(false)
  //#endregion

  //#region Form
  const storedIssueFile = issueFileOf(existing.data?.files ?? [])
  const hasIssueFile = storedIssueFile !== undefined
  const schema = useMemo(() => newsletterSchema(hasIssueFile, !isEdit), [hasIssueFile, isEdit])
  const values = useMemo(() => (existing.data ? toNewsletterFormValues(existing.data) : undefined), [existing.data])
  // A file sent or removed refetches the newsletter; `keepDirtyValues` keeps what was typed (and the files still queued) and not saved yet.
  const { control, handleSubmit, setValue, formState: { isDirty, isSubmitting } } = useForm<NewsletterFormValues>({ resolver: zodResolver(schema), defaultValues: emptyNewsletter(), values, resetOptions: { keepDirtyValues: true } })
  const sourceType = useWatch({ control, name: 'sourceType' })
  const status = useWatch({ control, name: 'status' })
  const allParishes = useWatch({ control, name: 'allParishes' })
  const publications = useMemo(() => lookupOptions(options.data?.publications ?? []), [options.data])
  const roles = useMemo(() => lookupOptions(options.data?.roles ?? []), [options.data])
  const parishes = useMemo(() => lookupOptions(options.data?.parishes ?? []), [options.data])
  const canWrite = access.canWrite && (id === undefined || existing.data?.item.isEditable === true)
  // The + of Publication: a person who may write this issue and the Data Acquisition lists.
  const canAddPublication = canWrite && supportAccess.canWrite
  //#endregion

  //#region Functions
  const goToList = () => { void navigate(NEWSLETTERS_PATH) }

  /** Runs one step after the save (a file, the status); a failure is reported with the API's message and the newsletter stays as saved. */
  const runStep = async <T,>(step: () => Promise<ApiResult<T>>): Promise<ApiResult<T> | undefined> => {
    try {
      return await step()
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
      return undefined
    }
  }
  //#endregion

  //#region Handlers
  const handleValid = async (v: NewsletterFormValues) => {
    setFormError(undefined)
    const issueFile = v.sourceType === NEWSLETTER_SOURCE_TYPE.file ? v.issueFile[0] : undefined
    const cover = v.cover[0]
    // The server publishes a File newsletter only once its file is stored (never on an insert): save a Draft, send the file, then save the chosen status.
    const publishAfterUpload = issueFile !== undefined && !hasIssueFile && isFileRequiredToPublish(v.status, v.sourceType)
    const first = publishAfterUpload ? asDraftNewsletter(v) : v
    let savedId = id
    let saved: ApiResult<unknown>
    try {
      if (id === undefined) {
        const created = await create.mutateAsync(toNewsletterInput(first))
        saved = created
        savedId = typeof created.data === 'number' ? created.data : undefined
      } else {
        saved = await update.mutateAsync(toNewsletterUpdateInput(id, first))
      }
    } catch (e) {
      setFormError(errorMessage(e))
      return
    }
    if (savedId === undefined) {
      notify.result(PAGE_TITLE, saved)
      goToList()
      return
    }
    const newsletterId = savedId
    const issueSent = issueFile ? await runStep(() => uploadIssueFile.mutateAsync({ newsletterId, file: issueFile })) : undefined
    const coverSent = cover ? await runStep(() => uploadCover.mutateAsync({ newsletterId, file: cover })) : undefined
    // The status step runs even when the file failed, so the API says why the newsletter stays a Draft.
    const published = publishAfterUpload ? await runStep(() => update.mutateAsync(toNewsletterUpdateInput(newsletterId, v))) : undefined
    notify.result(PAGE_TITLE, published ?? saved)
    const complete = (!issueFile || issueSent !== undefined) && (!cover || coverSent !== undefined) && (!publishAfterUpload || published !== undefined)
    if (complete) {
      goToList()
      return
    }
    if (id === undefined) {
      void navigate('/edit-newsletter', { state: { id: newsletterId }, replace: true })
      return
    }
    if (issueSent) setValue('issueFile', [])
    if (coverSent) setValue('cover', [])
  }

  const handleInvalid = (errors: FieldErrors<NewsletterFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  // The quick-added publication is in the refreshed options already: select it and close the dialog.
  const publicationAdded = (publicationId: number) => {
    setValue('publicationId', idToText(publicationId), { shouldValidate: true, shouldDirty: true })
    setPublicationAddOpen(false)
  }
  //#endregion

  //#region Render
  if (options.isLoading || (id !== undefined && existing.isLoading)) return <PageSpinner />
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  const item = existing.data?.item
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={isEdit ? 'Edit Newsletter' : 'Add Newsletter'} />
      <Form note={id !== undefined && !canWrite ? <Alert tone="info" title={PAGE_TITLE}>This newsletter is read only for you.</Alert> : undefined} id="formNewsletter" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionNewsletter" title="Details">
          <Show when={id !== undefined}>
            <FormGrid cols={4}>
              <FormTextField control={control} id="txtNewsletterId" name="newsletterId" label="Newsletter Id" disabled />
            </FormGrid>
          </Show>
          <FormGrid cols={4}>
            <FormTextField control={control} id="txtNewsletterTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={NEWSLETTER_FIELD_LIMITS.title} disabled={!canWrite} />
            <FormSelect control={control} id="ddlNewsletterPublication" name="publicationId" label="Publication" required placeholder="Select publication" options={publications} disabled={!canWrite}
              actionButton={canAddPublication ? <QuickAddButton id="ibtnAddNewsletterPublication" label="Add Publication" onClick={() => { setPublicationAddOpen(true) }} disabled={isSubmitting} /> : undefined} />
            <FormTextField control={control} id="txtNewsletterIssuePeriod" name="issuePeriod" label="Issue Period" placeholder="Enter issue period" hint="For example: Summer/Fall 2026 or Week of Nov 23." maxLength={NEWSLETTER_FIELD_LIMITS.issuePeriod} disabled={!canWrite} />
            <FormTextField control={control} id="dtpNewsletterIssueDate" name="issueDate" label="Issue Date" type="date" clearable={false} required placeholder="Select issue date" disabled={!canWrite} />
            <FormRadioGroup control={control} id="rdoNewsletterSourceType" name="sourceType" legend="Source Type" options={NEWSLETTER_SOURCE_TYPE_OPTIONS} inline required disabled={!canWrite} />
            <FormSwitch control={control} id="chkNewsletterCurrent" fieldAligned name="isCurrent" label="Current Issue" description="Show this issue as the current one of its publication; the previous current issue is cleared." disabled={!canWrite} />
            <Show when={sourceType === NEWSLETTER_SOURCE_TYPE.link}>
              <FormSpan>
                <FormTextField control={control} id="txtNewsletterExternalUrl" name="externalUrl" label="External Link" type="url" required placeholder="Enter external link" maxLength={NEWSLETTER_FIELD_LIMITS.url} disabled={!canWrite} />
              </FormSpan>
            </Show>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionNewsletterContent" title="Content">
          <FormGrid cols={4}>
            <FormSpan>
              <FormTextarea control={control} id="txtaNewsletterShortDescription" name="shortDescription" label="Short Description" placeholder="Enter short description" rows={3} maxLength={NEWSLETTER_FIELD_LIMITS.shortDescription} showCount disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionNewsletterPublishing" title="Publishing">
          <FormGrid cols={4}>
            <FormSelect control={control} id="ddlNewsletterStatus" name="status" label="Status" required placeholder="Select status" options={NEWSLETTER_STATUS_OPTIONS} clearable={false} disabled={!canWrite} />
            <FormTextField control={control} id="dtpNewsletterPublishAt" name="publishAt" label="Publish Date" type="datetime-local" clearable={false} required={status !== NEWSLETTER_STATUS.draft} placeholder="Select publish date" disabled={!canWrite} />
            <FormTextField control={control} id="dtpNewsletterExpiresAt" name="expiresAt" label="Expires At" type="datetime-local" clearable={false} placeholder="Select expires at" disabled={!canWrite} />
            <FormSwitch control={control} id="chkNewsletterFeatured" fieldAligned name="isFeatured" label="Featured" description="Mark this newsletter as featured." disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionNewsletterAudience" title="Audience">
          <Grid cols={3}>
            <FormSwitch control={control} id="chkNewsletterAllParishes" fieldAligned name="allParishes" label="All Parishes" description="Show the newsletter in every parish of the diocese." disabled={!canWrite} />
            <Show when={!allParishes}>
              <FormMultiSelect control={control} id="ddlNewsletterParishes" name="parishIds" label="Parishes" required placeholder="Select parishes" options={parishes} disabled={!canWrite} />
            </Show>
            <FormMultiSelect control={control} id="ddlNewsletterRoles" name="roleIds" label="Roles" hint="Leave empty to show the newsletter to every user of the chosen parishes." placeholder="Select roles" options={roles} disabled={!canWrite} />
          </Grid>
        </FormSection>
        <FormSection id="sectionNewsletterFiles" title="Files">
          <Grid cols={3}>
          <NewsletterCoverCard control={control} newsletterId={id} hasCover={item?.hasCover === true} coverName={item?.coverOriginalName ?? null} canWrite={canWrite} busy={isSubmitting} pageTitle={PAGE_TITLE} />
          <Show when={sourceType === NEWSLETTER_SOURCE_TYPE.file}>
            <NewsletterIssueFileCard
              control={control}
              newsletterId={id}
              issueFile={storedIssueFile}
              required={!hasIssueFile && isFileRequiredToPublish(status, sourceType)}
              canWrite={canWrite}
              isPublished={item !== undefined && isFileRequiredToPublish(idToText(item.status), idToText(item.sourceType))}
              busy={isSubmitting}
              pageTitle={PAGE_TITLE}
            />
          </Show>
          </Grid>
        </FormSection>
        <FormActions>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveNewsletter" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelNewsletter" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={publicationAddOpen}>
        <QuickAddModal open={publicationAddOpen} id="dlgAddNewsletterPublication" title="Add Publication" pageTitle={PAGE_TITLE} label="Publication" placeholder="Enter publication"
          maxLength={NEWSLETTER_PUBLICATION_FIELD_LIMITS.name} resolver={zodResolver(newsletterPublicationSchema)} onSave={(name) => createPublication.mutateAsync({ supportDataId: NEWSLETTER_SUPPORT_LIST.publication, name })}
          onSaved={publicationAdded} onClose={() => { setPublicationAddOpen(false) }} />
      </Show>
    </Stack>
  )
  //#endregion
}
