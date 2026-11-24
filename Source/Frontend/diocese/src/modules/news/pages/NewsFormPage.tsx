import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import {
  Form, FormActions, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormRichTextEditor, FormSection, FormSelect, FormSpan, FormSwitch, FormTagInput, FormTextField, FormTextarea,
} from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { NewsAttachmentsCard } from '../components/NewsAttachmentsCard'
import { NewsGalleryCard } from '../components/NewsGalleryCard'
import { useCreateNews, useNewsItem, useNewsOptions, useUpdateNews } from '../hooks/useNews'
import type { NewsFormValues } from '../types/News.types'
import { emptyNews, filesOfKind, lookupOptions, newsIdFromState, toNewsFormValues, toNewsInput, toNewsUpdateInput } from '../utils/newsUtils'
import { NEWS_FIELD_LIMITS, NEWS_FILE_KIND, NEWS_FORM_TYPE_OPTIONS, NEWS_STATUS_OPTIONS, newsSchema } from '../validators/News.validator'
import { NewsBannerCard } from './partials/NewsBannerCard'

const PAGE_TITLE = 'News'

/**
 * Add (`/add-news`) and edit (`/edit-news`, the id in `location.state`) a news item of the diocese. The first save switches the page to edit mode with the new
 * id, where the banner, the gallery images and the attachments are sent. Only an item the API marks `isEditable` can be changed.
 */
export default function NewsFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === '/edit-news'
  const id = isEdit ? newsIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to="/news" replace />
  return <NewsForm key={`${pathname}-${String(id ?? 0)}`} id={id} />
}

/**
 * The form of one item: Category, Type (Vatican or Diocese), Title, News Date, News Time, Author, Short Description, Description (rich text), Video URL, Source
 * URL, Tags, Status, Publish At, Expires At, Featured and the audience (All Parishes or the chosen Parishes, and the Roles; none means every user). Keyed by the
 * item, so another starts fresh.
 */
function NewsForm({ id }: { id: number | undefined }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/news')
  const options = useNewsOptions()
  const existing = useNewsItem(id)
  const create = useCreateNews()
  const update = useUpdateNews()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toNewsFormValues(existing.data) : undefined), [existing.data])
  // An upload of the banner, an image or an attachment refetches the item; `keepDirtyValues` keeps what was typed and not saved yet, so only the untouched fields take the fresh values.
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<NewsFormValues>({ resolver: zodResolver(newsSchema), defaultValues: emptyNews(), values, resetOptions: { keepDirtyValues: true } })
  const allParishes = useWatch({ control, name: 'allParishes' })
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  const parishes = useMemo(() => lookupOptions(options.data?.parishes ?? []), [options.data])
  const roles = useMemo(() => lookupOptions(options.data?.roles ?? []), [options.data])
  const canWrite = access.canWrite && (id === undefined || existing.data?.item.isEditable === true)
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/news') }
  //#endregion

  //#region Handlers
  const handleValid = async (v: NewsFormValues) => {
    setFormError(undefined)
    try {
      if (id === undefined) {
        const result = await create.mutateAsync(toNewsInput(v))
        notify.result(PAGE_TITLE, result)
        if (typeof result.data === 'number') void navigate('/edit-news', { state: { id: result.data }, replace: true })
        else goToList()
        return
      }
      notify.result(PAGE_TITLE, await update.mutateAsync(toNewsUpdateInput(id, v)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<NewsFormValues>) => {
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
        <Alert tone="info" title={PAGE_TITLE}>This news item is read only for you.</Alert>
      </Show>
      <Form id="formNews" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionNews" title="News">
          <FormGrid cols={2}>
            <FormSelect control={control} id="ddlNewsCategory" name="categoryId" label="Category" required placeholder="Select category" options={categories} disabled={!canWrite} />
            <FormRadioGroup control={control} id="rdoNewsType" name="newsType" legend="Type" required inline options={NEWS_FORM_TYPE_OPTIONS} disabled={!canWrite} />
            <FormSpan>
              <FormTextField control={control} id="txtNewsTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={NEWS_FIELD_LIMITS.title} disabled={!canWrite} />
            </FormSpan>
            <FormTextField control={control} id="dtpNewsDate" name="newsDate" label="News Date" type="date" required placeholder="Select news date" disabled={!canWrite} />
            <FormTextField control={control} id="dtpNewsTime" name="newsTime" label="News Time" type="time" placeholder="Select news time" disabled={!canWrite} />
            <FormTextField control={control} id="txtNewsAuthor" name="author" label="Author" placeholder="Enter author" maxLength={NEWS_FIELD_LIMITS.author} disabled={!canWrite} />
            <FormSpan>
              <FormTextarea control={control} id="txtaNewsShortDescription" name="shortDescription" label="Short Description" required placeholder="Enter short description" rows={3} maxLength={NEWS_FIELD_LIMITS.shortDescription} showCount disabled={!canWrite} />
            </FormSpan>
            <FormSpan>
              <FormRichTextEditor control={control} id="txtaNewsDescription" name="description" label="Description" placeholder="Enter description" minHeight={300} disabled={!canWrite} />
            </FormSpan>
            <FormTextField control={control} id="txtNewsVideoUrl" name="videoUrl" label="Video URL" type="url" placeholder="Enter video URL" maxLength={NEWS_FIELD_LIMITS.url} disabled={!canWrite} />
            <FormTextField control={control} id="txtNewsSourceUrl" name="sourceUrl" label="Source URL" type="url" placeholder="Enter source URL" maxLength={NEWS_FIELD_LIMITS.url} disabled={!canWrite} />
            <FormSpan>
              <FormTagInput control={control} id="txtNewsTags" name="tags" label="Tags" placeholder="Enter tags" maxTags={NEWS_FIELD_LIMITS.tagsMax} disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionNewsPublishing" title="Publishing">
          <FormGrid cols={2}>
            <FormSelect control={control} id="ddlNewsStatus" name="status" label="Status" required placeholder="Select status" options={NEWS_STATUS_OPTIONS} searchable={false} clearable={false} disabled={!canWrite} />
            <FormSwitch control={control} id="chkNewsFeatured" name="isFeatured" label="Featured" description="Mark this item as featured." disabled={!canWrite} />
            <FormTextField control={control} id="dtpNewsPublishAt" name="publishAt" label="Publish At" type="datetime-local" required placeholder="Select publish at" disabled={!canWrite} />
            <FormTextField control={control} id="dtpNewsExpiresAt" name="expiresAt" label="Expires At" type="datetime-local" placeholder="Select expires at" disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionNewsAudience" title="Audience">
          <FormGrid cols={2}>
            <FormSpan>
              <FormSwitch control={control} id="chkNewsAllParishes" name="allParishes" label="All Parishes" description="Show the news in every parish of the diocese." disabled={!canWrite} />
            </FormSpan>
            <Show when={!allParishes}>
              <FormSpan>
                <FormMultiSelect control={control} id="ddlNewsParishes" name="parishIds" label="Parishes" required placeholder="Select parishes" options={parishes} disabled={!canWrite} />
              </FormSpan>
            </Show>
            <FormSpan>
              <FormMultiSelect control={control} id="ddlNewsRoles" name="roleIds" label="Roles" hint="Leave empty to show the news to every user of the chosen parishes." placeholder="Select roles" options={roles} disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormActions variant={id === undefined ? 'bar' : 'inline'}>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveNews" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelNews" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={id === undefined && access.canWrite}>
        <Alert tone="info" title={PAGE_TITLE}>Save the news first to add the banner, the gallery images and the attachments.</Alert>
      </Show>
      {id !== undefined && detail
        ? (
            <>
              <NewsBannerCard newsId={id} hasBanner={detail.item.hasBanner} bannerName={detail.item.bannerOriginalName} canWrite={canWrite} pageTitle={PAGE_TITLE} />
              <NewsGalleryCard newsId={id} images={filesOfKind(detail.files, NEWS_FILE_KIND.image)} canWrite={canWrite} pageTitle={PAGE_TITLE} />
              <NewsAttachmentsCard newsId={id} attachments={filesOfKind(detail.files, NEWS_FILE_KIND.attachment)} canWrite={canWrite} pageTitle={PAGE_TITLE} />
            </>
          )
        : null}
    </Stack>
  )
  //#endregion
}
