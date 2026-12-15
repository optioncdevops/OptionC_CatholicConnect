import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormFileDropzone, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormRichTextEditor, FormSection, FormSelect, FormSpan, FormTextField, QuickAddButton, QuickAddModal } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useCreatePostSupportData, usePost, usePostOptions, useSavePost } from '../hooks/usePosts'
import type { PostFormValues, PostQuickAddList, PostRouteState } from '../types/Post.types'
import { POST_KINDS, POST_QUICK_ADDS, emptyPost, lookupOptions, postStateFrom, toPostFormValues, toPostInput } from '../utils/postUtils'
import { POST_FIELD_LIMITS, POST_FILE_LIMITS, POST_LIST_LIMITS, POST_STATUS_OPTIONS, postQuickAddSchema, postSchema } from '../validators/Post.validator'

/** Add (`/add-post`) and edit (`/edit-post`) a blog or forum post; `{ kind, id }` come in `location.state`. */
export default function PostFormPage() {
  const { pathname, state } = useLocation()
  const route = postStateFrom(state)
  const isEdit = pathname === '/edit-post'
  if (!route || (isEdit && route.id === undefined)) return <Navigate to="/blogs" replace />
  return <PostForm key={`${pathname}-${route.kind}-${String(route.id ?? 0)}`} route={isEdit ? route : { ...route, id: undefined }} />
}

/**
 * The post form (legacy `AddBlogDetails`, `AddForumDetails`): the title, the date, the category and the tags (the Data Acquisition lists), the media link, the
 * content, the status and, for a blog, the image (JPEG or PNG of at most 2 MB, P59). Cancel and a saved form return to the list of the kind.
 */
function PostForm({ route }: { route: PostRouteState }) {
  //#region Hooks
  const navigate = useNavigate()
  const { kind, id } = route
  const config = POST_KINDS[kind]
  const pageTitle = `${config.single} Details`
  const access = useFeatureAccess(config.menuPath)
  const options = usePostOptions(kind)
  const existing = usePost(kind, id)
  const save = useSavePost(kind)
  const createSupportData = useCreatePostSupportData()
  /** The + of Category and Tags: the Data Acquisition lists, so the person needs its write right as well as this page's. */
  const canAddToLists = useFeatureAccess('/data-acquisition').canWrite && access.canWrite
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  /** The list whose quick add dialog is open. */
  const [quickAdd, setQuickAdd] = useState<PostQuickAddList>()
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toPostFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, getValues, setValue, formState: { isSubmitting, isDirty } } = useForm<PostFormValues>({ resolver: zodResolver(postSchema), defaultValues: emptyPost(), values })
  const categories = useMemo(() => lookupOptions((options.data?.categories ?? []).map((item) => ({ id: item.id, name: item.name }))), [options.data])
  const tags = useMemo(() => lookupOptions((options.data?.tags ?? []).map((item) => ({ id: item.id, name: item.name }))), [options.data])
  //#endregion

  //#region Functions
  const goToList = () => { void navigate(config.menuPath) }

  /** The + of a list, for a person who may add to it. */
  const quickAddButton = (list: PostQuickAddList) => (canAddToLists
    ? <QuickAddButton id={POST_QUICK_ADDS[list].buttonId} label={POST_QUICK_ADDS[list].title} disabled={isSubmitting} onClick={() => { setQuickAdd(list) }} />
    : undefined)
  //#endregion

  //#region Handlers
  const handleValid = async (v: PostFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toPostInput(id, v)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<PostFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  /** The new row is in the refetched options: a category is selected, a tag is added to the chosen ones; the dialog closes. */
  const handleQuickAddSaved = (newId: number) => {
    if (quickAdd === 'category') setValue('categoryId', idToText(newId), { shouldDirty: true, shouldValidate: true })
    if (quickAdd === 'tag') setValue('tagIds', [...getValues('tagIds'), idToText(newId)], { shouldDirty: true, shouldValidate: true })
    setQuickAdd(undefined)
  }
  //#endregion

  //#region Render
  if (options.isLoading || (id !== undefined && existing.isLoading)) return <PageSpinner />
  if (options.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form note={categories.length === 0 ? <Alert tone="info" title={pageTitle}>Add the categories and tags on the Blogs And Forums tabs of Data Acquisition first.</Alert> : undefined} id="formPost" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionPost" title={config.single}>
          <FormGrid>
            <FormSpan>
              <FormTextField control={control} id="txtPostTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={POST_FIELD_LIMITS.title} disabled={!access.canWrite} />
            </FormSpan>
            <FormTextField control={control} id="dtpPostDate" name="postDate" label="Date" type="date" required placeholder="Select date" disabled={!access.canWrite} />
            <FormSelect control={control} id="ddlPostCategory" name="categoryId" label="Category" required placeholder="Select category" options={categories} disabled={!access.canWrite} actionButton={quickAddButton('category')} />
            <FormMultiSelect control={control} id="ddlPostTags" name="tagIds" label="Tags" placeholder="Select tags" options={tags} disabled={!access.canWrite} actionButton={quickAddButton('tag')} />
            <FormTextField control={control} id="txtPostMediaLink" name="mediaLink" label="Media Link" placeholder="Enter media link" maxLength={POST_FIELD_LIMITS.mediaLink} disabled={!access.canWrite} />
            <FormSpan>
              <FormRichTextEditor control={control} id="txtaPostContent" name="content" label="Content" required placeholder="Enter content" minHeight={260} disabled={!access.canWrite} />
            </FormSpan>
            <FormRadioGroup control={control} id="rdoPostStatus" name="status" legend="Status" required inline options={[...POST_STATUS_OPTIONS]} />
            <Show when={kind === 'blog' && access.canWrite}>
              <FormSpan>
                <FormFileDropzone
                  control={control}
                  id="filePostImage"
                  name="image"
                  label="Upload Image"
                  hint={existing.data?.hasImage ? `Current image: ${existing.data.imageOriginalName ?? '-'}. Choose an image only to replace it.` : 'A JPEG or PNG image.'}
                  extensions={POST_FILE_LIMITS.extensions}
                  maxSizeMb={POST_FILE_LIMITS.maxSizeMb}
                  onReject={(message) => { notify.warning(pageTitle, message) }}
                />
              </FormSpan>
            </Show>
            <Show when={kind === 'blog' && access.canWrite && existing.data?.hasImage === true}>
              <FormCheckbox control={control} id="chkRemovePostImage" name="removeImage" label="Remove Image" />
            </Show>
          </FormGrid>
        </FormSection>
        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSavePost" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelPost" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      {quickAdd !== undefined && (
        <QuickAddModal open id={POST_QUICK_ADDS[quickAdd].dialogId} title={POST_QUICK_ADDS[quickAdd].title} pageTitle={pageTitle} label={POST_QUICK_ADDS[quickAdd].label}
          placeholder={POST_QUICK_ADDS[quickAdd].placeholder} maxLength={POST_LIST_LIMITS.name} resolver={zodResolver(postQuickAddSchema(quickAdd))}
          onSave={(name) => createSupportData.mutateAsync({ supportDataId: POST_QUICK_ADDS[quickAdd].supportDataId, name })} onSaved={handleQuickAddSaved} onClose={() => { setQuickAdd(undefined) }} />
      )}
    </Stack>
  )
  //#endregion
}