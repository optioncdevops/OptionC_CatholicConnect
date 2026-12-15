import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import {
  Form, FormActions, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormRichTextEditor, FormSection, FormSelect, FormSpan, FormSwitch, FormTagInput, FormTextField, FormTextarea, QuickAddButton, QuickAddModal,
} from '@app/components/formControls'
import { Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { NewsAttachmentsCard } from '../components/NewsAttachmentsCard'
import { NewsGalleryCard } from '../components/NewsGalleryCard'
import { useCreateNews, useCreateNewsCategory, useNewsItem, useNewsOptions, useUpdateNews, useUploadNewsBanner, useUploadNewsFile } from '../hooks/useNews'
import type { NewsFormValues } from '../types/News.types'
import { DATA_ACQUISITION_PATH, emptyNews, filesOfKind, lookupOptions, newsIdFromState, toNewsFormValues, toNewsInput, toNewsUpdateInput } from '../utils/newsUtils'
import {
  NEWS_CATEGORY_FIELD_LIMITS, NEWS_FIELD_LIMITS, NEWS_FILE_KIND, NEWS_FORM_TYPE_OPTIONS, NEWS_STATUS, NEWS_STATUS_OPTIONS, NEWS_SUPPORT_LIST, newsCategorySchema, newsSchema,
} from '../validators/News.validator'
import { NewsBannerCard } from './partials/NewsBannerCard'

const PAGE_TITLE = 'News'

/**
 * Add (`/add-news`) and edit (`/edit-news`, the id in `location.state`) a news item of the diocese. The banner, the gallery images and the attachments picked
 * in the Files section are queued and sent by Save after the item is saved. Only an item the API marks `isEditable` can be changed.
 */
export default function NewsFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === '/edit-news'
  const id = isEdit ? newsIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to="/news" replace />
  return <NewsForm key={`${pathname}-${String(id ?? 0)}`} id={id} />
}

/**
 * The form of one item, in five sections: Details (Title, Category, Type (Vatican or Diocese), News Date, News Time, Author, Video URL, Source URL), Content
 * (Short Description, Description (rich text), Tags), Publishing (Status, Publish At, Expires At, Featured), Audience (All Parishes or the chosen Parishes, and
 * the Roles; none means every user) and Files (Banner, Gallery Images, Attachments). Keyed by the item, so another starts fresh.
 */
function NewsForm({ id }: { id: number | undefined }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/news')
  const supportAccess = useFeatureAccess(DATA_ACQUISITION_PATH)
  const options = useNewsOptions()
  const existing = useNewsItem(id)
  const create = useCreateNews()
  const update = useUpdateNews()
  const uploadBanner = useUploadNewsBanner()
  const uploadFile = useUploadNewsFile()
  const createCategory = useCreateNewsCategory()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [bannerQueue, setBannerQueue] = useState<File[]>([])
  const [galleryQueue, setGalleryQueue] = useState<File[]>([])
  const [attachmentQueue, setAttachmentQueue] = useState<File[]>([])
  const [categoryAddOpen, setCategoryAddOpen] = useState(false)
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toNewsFormValues(existing.data) : undefined), [existing.data])
  // A removal of the banner, an image or an attachment refetches the item; `keepDirtyValues` keeps what was typed and not saved yet, so only the untouched fields take the fresh values.
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<NewsFormValues>({ resolver: zodResolver(newsSchema), defaultValues: emptyNews(), values, resetOptions: { keepDirtyValues: true } })
  const allParishes = useWatch({ control, name: 'allParishes' })
  const status = useWatch({ control, name: 'status' })
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  const parishes = useMemo(() => lookupOptions(options.data?.parishes ?? []), [options.data])
  const roles = useMemo(() => lookupOptions(options.data?.roles ?? []), [options.data])
  const canWrite = access.canWrite && (id === undefined || existing.data?.item.isEditable === true)
  // The + of Category: a person who may write this item and the Data Acquisition lists.
  const canAddCategory = canWrite && supportAccess.canWrite
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/news') }

  /** Sends the files of one queue one by one; a refused file is reported with the API's message and the rest still go. Answers the files that failed. */
  const sendEach = async (files: File[], send: (file: File) => Promise<unknown>): Promise<File[]> => {
    const failed: File[] = []
    for (const file of files) {
      try {
        await send(file)
      } catch (e) {
        notify.failure(PAGE_TITLE, e)
        failed.push(file)
      }
    }
    return failed
  }

  /** Sends the queued banner, gallery images and attachments to the saved item; the failed ones stay queued. Answers whether every file was sent. */
  const sendQueued = async (newsId: number): Promise<boolean> => {
    const banner = await sendEach(bannerQueue, (file) => uploadBanner.mutateAsync({ newsId, file }))
    const gallery = await sendEach(galleryQueue, (file) => uploadFile.mutateAsync({ newsId, kind: NEWS_FILE_KIND.image, file }))
    const attachments = await sendEach(attachmentQueue, (file) => uploadFile.mutateAsync({ newsId, kind: NEWS_FILE_KIND.attachment, file }))
    setBannerQueue(banner)
    setGalleryQueue(gallery)
    setAttachmentQueue(attachments)
    return [banner, gallery, attachments].every((files) => files.length === 0)
  }
  //#endregion

  //#region Handlers
  const handleValid = async (v: NewsFormValues) => {
    setFormError(undefined)
    let newsId: number | undefined
    try {
      if (id === undefined) {
        const result = await create.mutateAsync(toNewsInput(v))
        notify.result(PAGE_TITLE, result)
        newsId = typeof result.data === 'number' ? result.data : undefined
      } else {
        notify.result(PAGE_TITLE, await update.mutateAsync(toNewsUpdateInput(id, v)))
        newsId = id
      }
    } catch (e) {
      setFormError(errorMessage(e))
      return
    }
    if (newsId === undefined || await sendQueued(newsId)) {
      goToList()
      return
    }
    // A file was refused: a new item opens in edit mode so the files can be sent again; an edited item stays here with the failed files still queued.
    if (id === undefined) void navigate('/edit-news', { state: { id: newsId }, replace: true })
  }

  const handleInvalid = (errors: FieldErrors<NewsFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  // The quick-added category is in the refreshed options already: select it and close the dialog.
  const categoryAdded = (categoryId: number) => {
    setValue('categoryId', idToText(categoryId), { shouldValidate: true, shouldDirty: true })
    setCategoryAddOpen(false)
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
      <Form note={id !== undefined && !canWrite ? <Alert tone="info" title={PAGE_TITLE}>This news item is read only for you.</Alert> : undefined} id="formNews" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionNews" title="Details">
          <Show when={id !== undefined}>
            <FormGrid cols={4}>
              <FormTextField control={control} id="txtNewsId" name="newsId" label="News Id" disabled />
            </FormGrid>
          </Show>
          {/* Title two thirds of the row (8 of 12), Category one third (4 of 12). */}
          <Grid cols="2-1">
            <FormTextField control={control} id="txtNewsTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={NEWS_FIELD_LIMITS.title} disabled={!canWrite} />
            <FormSelect control={control} id="ddlNewsCategory" name="categoryId" label="Category" required placeholder="Select category" options={categories} disabled={!canWrite}
              actionButton={canAddCategory ? <QuickAddButton id="ibtnAddNewsCategory" label="Add News Category" onClick={() => { setCategoryAddOpen(true) }} disabled={isSubmitting} /> : undefined} />
          </Grid>
          <FormGrid cols={4}>
            <FormRadioGroup control={control} id="rdoNewsType" name="newsType" legend="Type" required inline options={NEWS_FORM_TYPE_OPTIONS} disabled={!canWrite} />
            <FormTextField control={control} id="dtpNewsDate" name="newsDate" label="News Date" type="date" required placeholder="Select news date" disabled={!canWrite} />
            <FormTextField control={control} id="dtpNewsTime" name="newsTime" label="News Time" type="time" placeholder="Select news time" disabled={!canWrite} />
            <FormTextField control={control} id="txtNewsAuthor" name="author" label="Author" placeholder="Enter author" maxLength={NEWS_FIELD_LIMITS.author} disabled={!canWrite} />
          </FormGrid>
          {/* Video URL and Source URL half of the row each (6 of 12). */}
          <FormGrid cols={2}>
            <FormTextField control={control} id="txtNewsVideoUrl" name="videoUrl" label="Video URL" type="url" placeholder="Enter video URL" maxLength={NEWS_FIELD_LIMITS.url} disabled={!canWrite} />
            <FormTextField control={control} id="txtNewsSourceUrl" name="sourceUrl" label="Source URL" type="url" placeholder="Enter source URL" maxLength={NEWS_FIELD_LIMITS.url} disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionNewsContent" title="Content">
          <FormGrid cols={4}>
            <FormSpan>
              <FormTextarea control={control} id="txtaNewsShortDescription" name="shortDescription" label="Short Description" required placeholder="Enter short description" rows={3} maxLength={NEWS_FIELD_LIMITS.shortDescription} showCount disabled={!canWrite} />
            </FormSpan>
            <FormSpan>
              <FormRichTextEditor control={control} id="txtaNewsDescription" name="description" label="Description" placeholder="Enter description" minHeight={300} disabled={!canWrite} />
            </FormSpan>
            <FormSpan>
              <FormTagInput control={control} id="txtNewsTags" name="tags" label="Tags" hint="Press Enter to add each tag." placeholder="Enter tags" maxTags={NEWS_FIELD_LIMITS.tagsMax} disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionNewsPublishing" title="Publishing">
          <FormGrid cols={4}>
            <FormSelect control={control} id="ddlNewsStatus" name="status" label="Status" required placeholder="Select status" options={NEWS_STATUS_OPTIONS} searchable={false} clearable={false} disabled={!canWrite} />
            <FormTextField control={control} id="dtpNewsPublishDate" name="publishDate" label="Publish Date" type="date" required={status !== NEWS_STATUS.draft} placeholder="Select publish date" disabled={!canWrite} />
            <FormTextField control={control} id="tmpNewsPublishAt" name="publishTime" label="Publish At" type="time" placeholder="Select publish at" disabled={!canWrite} />
            <FormTextField control={control} id="dtpNewsExpiresAt" name="expiresAt" label="Expires At" type="datetime-local" placeholder="Select expires at" disabled={!canWrite} />
            <FormSwitch control={control} id="chkNewsFeatured" fieldAligned name="isFeatured" label="Featured" description="Mark this item as featured." disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionNewsAudience" title="Audience">
          <FormGrid cols={4}>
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
        <FormSection id="sectionNewsFiles" title="Files">
          <NewsBannerCard newsId={id} hasBanner={detail?.item.hasBanner ?? false} bannerName={detail?.item.bannerOriginalName ?? null} canWrite={canWrite} pageTitle={PAGE_TITLE} queued={bannerQueue} onQueue={setBannerQueue} busy={isSubmitting} />
          <NewsGalleryCard newsId={id} images={filesOfKind(detail?.files ?? [], NEWS_FILE_KIND.image)} canWrite={canWrite} pageTitle={PAGE_TITLE} level="secondary" queued={galleryQueue} onQueue={setGalleryQueue} busy={isSubmitting} />
          <NewsAttachmentsCard newsId={id} attachments={filesOfKind(detail?.files ?? [], NEWS_FILE_KIND.attachment)} canWrite={canWrite} pageTitle={PAGE_TITLE} level="secondary" queued={attachmentQueue} onQueue={setAttachmentQueue} busy={isSubmitting} />
        </FormSection>
        <FormActions>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveNews" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelNews" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={categoryAddOpen}>
        <QuickAddModal open={categoryAddOpen} id="dlgAddNewsCategory" title="Add News Category" pageTitle={PAGE_TITLE} label="News Category" placeholder="Enter news category"
          maxLength={NEWS_CATEGORY_FIELD_LIMITS.name} resolver={zodResolver(newsCategorySchema)} onSave={(name) => createCategory.mutateAsync({ supportDataId: NEWS_SUPPORT_LIST.newsCategory, name })}
          onSaved={categoryAdded} onClose={() => { setCategoryAddOpen(false) }} />
      </Show>
    </Stack>
  )
  //#endregion
}
