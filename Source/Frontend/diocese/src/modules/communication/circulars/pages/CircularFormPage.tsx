import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage, type ApiResult } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import {
  Form, FormActions, FormGrid, FormMultiSelect, FormRequiredNote, FormRichTextEditor, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormTextarea, QuickAddButton, QuickAddModal,
} from '@app/components/formControls'
import { Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { CircularAttachmentsCard } from '../components/CircularAttachmentsCard'
import { useCircularItem, useCircularOptions, useCreateCircular, useCreateCircularSupportData, useUpdateCircular, useUploadCircularAttachment, useUploadCircularFile } from '../hooks/useCircular'
import type { CircularFormValues } from '../types/Circular.types'
import {
  CIRCULARS_PATH, DATA_ACQUISITION_PATH, asDraftCircular, attachmentsOf, circularFileOf, circularIdFromState, emptyCircular, isPublishedCircular, lookupOptions, publishesAfterUpload,
  toCircularFormValues, toCircularInput, toCircularUpdateInput,
} from '../utils/circularUtils'
import {
  CIRCULAR_FIELD_LIMITS, CIRCULAR_FORM_STATUS_OPTIONS, CIRCULAR_STATUS, CIRCULAR_SUPPORT_FIELD_LIMITS, CIRCULAR_SUPPORT_LIST, circularCategorySchema, circularIssuerSchema, circularPublishFileError, circularSchema,
} from '../validators/Circular.validator'
import { CircularFileCard } from './partials/CircularFileCard'
import { CircularSupersedesSelect } from './partials/CircularSupersedesSelect'

const PAGE_TITLE = 'Circulars'

/**
 * Add (`/add-circular`) and edit (`/edit-circular`, the id in `location.state`) a circular of the diocese, with its circular file and attachments: Save sends the form and
 * then the picked files. Only a circular the API marks `isEditable` can be changed.
 */
export default function CircularFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === '/edit-circular'
  const id = isEdit ? circularIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to={CIRCULARS_PATH} replace />
  return <CircularForm key={`${pathname}-${String(id ?? 0)}`} id={id} />
}

/**
 * The form of one diocese circular, four short fields to a row: Details (Number (empty: numbered by the server), Issue Date, Effective Date, Language, Issued By,
 * Category, Supersedes), Content (Title, Short Description, Content (rich text), Read-Out Instruction), Acknowledgment (Required, Due Date; shown only while Status is Published), Publishing (Status (Draft or
 * Published), Publish At, Expires At, Featured), Audience (All Parishes or the chosen Parishes, and the Roles; none means every user) and Files (the circular file and the
 * attachments). Save creates or updates the circular, then uploads the picked circular file and attachments one by one; a circular saved as Published without a stored
 * file is saved as a Draft first and published by a second update once its file is uploaded (the server's rule). Keyed by the circular, so another starts fresh.
 */
function CircularForm({ id }: { id: number | undefined }) {
  //#region Hooks
  const isEdit = id !== undefined
  const navigate = useNavigate()
  const access = useFeatureAccess(CIRCULARS_PATH)
  const supportAccess = useFeatureAccess(DATA_ACQUISITION_PATH)
  const options = useCircularOptions()
  const existing = useCircularItem(id)
  const create = useCreateCircular()
  const update = useUpdateCircular()
  const uploadFile = useUploadCircularFile()
  const uploadAttachment = useUploadCircularAttachment()
  const createSupportData = useCreateCircularSupportData()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [fileError, setFileError] = useState<string>()
  const [queuedFile, setQueuedFile] = useState<File[]>([])
  const [queuedAttachments, setQueuedAttachments] = useState<File[]>([])
  const [issuerAddOpen, setIssuerAddOpen] = useState(false)
  const [categoryAddOpen, setCategoryAddOpen] = useState(false)
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toCircularFormValues(existing.data) : undefined), [existing.data])
  // A removed file refetches the circular; `keepDirtyValues` keeps what was typed and not saved yet.
  const { control, handleSubmit, reset, setValue, formState: { isDirty, isSubmitting } } = useForm<CircularFormValues>({ resolver: zodResolver(circularSchema(!isEdit)), defaultValues: emptyCircular(), values, resetOptions: { keepDirtyValues: true } })
  const status = useWatch({ control, name: 'status' })
  const isAcknowledgmentRequired = useWatch({ control, name: 'isAcknowledgmentRequired' })
  const allParishes = useWatch({ control, name: 'allParishes' })
  const parishes = useMemo(() => lookupOptions(options.data?.parishes ?? []), [options.data])
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  const issuers = useMemo(() => lookupOptions(options.data?.issuers ?? []), [options.data])
  const languages = useMemo(() => lookupOptions(options.data?.languages ?? []), [options.data])
  const roles = useMemo(() => lookupOptions(options.data?.roles ?? []), [options.data])
  const canWrite = access.canWrite && (id === undefined || existing.data?.item.isEditable === true)
  // The + of Issued By and Category: a person who may write this circular and the Data Acquisition lists.
  const canAddLookup = canWrite && supportAccess.canWrite
  const item = existing.data?.item
  const supersedes = useMemo(() => (item?.supersedesId ? { id: item.supersedesId, circularNumber: item.supersedesNumber ?? '' } : undefined), [item])
  const files = existing.data?.files ?? []
  const storedFile = circularFileOf(files)
  const isPublishing = status === CIRCULAR_STATUS.published
  const isFileRequired = isPublishing && storedFile === undefined
  //#endregion

  //#region Functions
  const goToList = () => { void navigate(CIRCULARS_PATH) }

  /** Uploads the picked circular file, then the picked attachments one by one; each sent file leaves the queue, so a failure keeps only what was not sent. */
  const sendQueuedFiles = async (circularId: number) => {
    const file = queuedFile[0]
    if (file) {
      await uploadFile.mutateAsync({ circularId, file })
      setQueuedFile([])
    }
    for (const attachment of queuedAttachments) {
      await uploadAttachment.mutateAsync({ circularId, file: attachment })
      setQueuedAttachments((current) => current.filter((queued) => queued !== attachment))
    }
  }

  /** After a failed upload or publish the circular stays as saved: a new one opens in edit mode, an edited one shows the values the server holds. */
  const keepSaved = (circularId: number, saved: CircularFormValues) => {
    if (id === undefined) void navigate('/edit-circular', { state: { id: circularId }, replace: true })
    else reset(saved)
  }
  //#endregion

  //#region Handlers
  const handleValid = async (v: CircularFormValues) => {
    setFormError(undefined)
    setFileError(undefined)
    const publishError = circularPublishFileError(v.status, storedFile !== undefined || queuedFile.length > 0)
    if (publishError) {
      setFileError(publishError)
      notify.error(PAGE_TITLE, [publishError])
      return
    }
    const publishLater = publishesAfterUpload(v.status, storedFile !== undefined)
    const first = publishLater ? asDraftCircular(v) : v
    let circularId = id
    let result: Pick<ApiResult<unknown>, 'statusCode' | 'statusMessage'>
    try {
      if (circularId === undefined) {
        const created = await create.mutateAsync(toCircularInput(first))
        result = created
        if (typeof created.data !== 'number') {
          notify.result(PAGE_TITLE, created)
          goToList()
          return
        }
        circularId = created.data
      } else {
        result = await update.mutateAsync(toCircularUpdateInput(circularId, first))
      }
    } catch (e) {
      setFormError(errorMessage(e))
      return
    }
    try {
      await sendQueuedFiles(circularId)
      if (publishLater) {
        const published = await update.mutateAsync(toCircularUpdateInput(circularId, v))
        if (id !== undefined) result = published
      }
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
      keepSaved(circularId, first)
      return
    }
    notify.result(PAGE_TITLE, result)
    goToList()
  }

  const handleInvalid = (errors: FieldErrors<CircularFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const queueFile = (next: File[]) => {
    setQueuedFile(next)
    if (next.length > 0) setFileError(undefined)
  }

  // A quick-added issuer or category is in the refreshed options already: select it and close its dialog.
  const issuerAdded = (issuerId: number) => {
    setValue('issuedById', idToText(issuerId), { shouldValidate: true, shouldDirty: true })
    setIssuerAddOpen(false)
  }

  const categoryAdded = (categoryId: number) => {
    setValue('categoryId', idToText(categoryId), { shouldValidate: true, shouldDirty: true })
    setCategoryAddOpen(false)
  }
  //#endregion

  //#region Render
  if (options.isLoading || (id !== undefined && existing.isLoading)) return <PageSpinner />
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  const hasQueued = queuedFile.length > 0 || queuedAttachments.length > 0
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={isEdit ? 'Edit Circular' : 'Add Circular'} />
      <Form note={id !== undefined && !canWrite ? <Alert tone="info" title={PAGE_TITLE}>This circular is read only for you.</Alert> : undefined} id="formCircular" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty || hasQueued} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionCircular" title="Details">
          <FormGrid cols={4}>
            <FormTextField control={control} id="txtCircularNumber" name="circularNumber" label="Circular Number" autoFocus placeholder="Enter circular number" hint="Leave empty to number it automatically." maxLength={CIRCULAR_FIELD_LIMITS.circularNumber} disabled={!canWrite} />
            <FormTextField control={control} id="dtpCircularIssueDate" name="issueDate" label="Issue Date" type="date" clearable={false} required placeholder="Select issue date" disabled={!canWrite} />
            <FormTextField control={control} id="dtpCircularEffectiveDate" name="effectiveDate" label="Effective Date" type="date" clearable={false} placeholder="Select effective date" disabled={!canWrite} />
            <FormSelect control={control} id="ddlCircularLanguage" name="languageId" label="Language" placeholder="Select language" options={languages} disabled={!canWrite} />
            <FormSelect control={control} id="ddlCircularIssuedBy" name="issuedById" label="Issued By" required placeholder="Select issued by" options={issuers} disabled={!canWrite}
              actionButton={canAddLookup ? <QuickAddButton id="ibtnAddCircularIssuer" label="Add Circular Issuer" onClick={() => { setIssuerAddOpen(true) }} disabled={isSubmitting} /> : undefined} />
            <FormSelect control={control} id="ddlCircularCategory" name="categoryId" label="Category" required placeholder="Select category" options={categories} disabled={!canWrite}
              actionButton={canAddLookup ? <QuickAddButton id="ibtnAddCircularCategory" label="Add Circular Category" onClick={() => { setCategoryAddOpen(true) }} disabled={isSubmitting} /> : undefined} />
            <CircularSupersedesSelect control={control} circularId={id} current={supersedes} disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionCircularContent" title="Content">
          <FormGrid cols={4}>
            <FormSpan span={2}>
              <FormTextField control={control} id="txtCircularTitle" name="title" label="Title" required placeholder="Enter title" maxLength={CIRCULAR_FIELD_LIMITS.title} disabled={!canWrite} />
            </FormSpan>
            <FormSpan span={2}>
              <FormTextField control={control} id="txtCircularReadOutInstruction" name="readOutInstruction" label="Read-Out Instruction" placeholder="Enter read-out instruction" hint="For example: Read at all Masses on 6 December 2026." maxLength={CIRCULAR_FIELD_LIMITS.readOutInstruction} disabled={!canWrite} />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaCircularShortDescription" name="shortDescription" label="Short Description" required placeholder="Enter short description" rows={3} maxLength={CIRCULAR_FIELD_LIMITS.shortDescription} showCount disabled={!canWrite} />
            </FormSpan>
            <FormSpan>
              <FormRichTextEditor control={control} id="txtaCircularContent" name="content" label="Content" placeholder="Enter content" minHeight={300} maxLength={CIRCULAR_FIELD_LIMITS.contentText} disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <Show when={isPublishing}>
          <FormSection id="sectionCircularAcknowledgment" title="Acknowledgment">
            <FormGrid cols={4}>
              <FormSwitch control={control} id="chkCircularAcknowledgmentRequired" fieldAligned name="isAcknowledgmentRequired" label="Acknowledgment Required" description="Each target parish acknowledges the circular once for the whole parish." disabled={!canWrite} />
              <Show when={isAcknowledgmentRequired}>
                <FormTextField control={control} id="dtpCircularAcknowledgmentDueDate" name="acknowledgmentDueDate" label="Acknowledgment Due Date" type="date" clearable={false} required placeholder="Select acknowledgment due date" disabled={!canWrite} />
              </Show>
            </FormGrid>
          </FormSection>
        </Show>
        <FormSection id="sectionCircularPublishing" title="Publishing">
          <FormGrid cols={4}>
            <FormSelect control={control} id="ddlCircularStatus" name="status" label="Status" required placeholder="Select status" options={CIRCULAR_FORM_STATUS_OPTIONS} clearable={false} disabled={!canWrite} />
            <FormTextField control={control} id="dtpCircularPublishAt" name="publishAt" label="Publish At" type="datetime-local" clearable={false} required placeholder="Select publish at" disabled={!canWrite} />
            <FormTextField control={control} id="dtpCircularExpiresAt" name="expiresAt" label="Expires At" type="datetime-local" clearable={false} placeholder="Select expires at" disabled={!canWrite} />
            <FormSwitch control={control} id="chkCircularFeatured" fieldAligned name="isFeatured" label="Featured" description="Mark this circular as featured." disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionCircularAudience" title="Audience">
          {/* All Parishes, Parishes and Roles share one row (owner request 2026-12-18); on a narrow screen they stack. */}
          <Grid cols={3}>
            <FormSwitch control={control} id="chkCircularAllParishes" fieldAligned name="allParishes" label="All Parishes" description="Send the circular to every parish of the diocese." disabled={!canWrite} />
            <Show when={!allParishes}>
              <FormMultiSelect control={control} id="ddlCircularParishes" name="parishIds" label="Parishes" required placeholder="Select parishes" options={parishes} disabled={!canWrite} />
            </Show>
            <FormMultiSelect control={control} id="ddlCircularRoles" name="roleIds" label="Roles" hint="Leave empty to show the circular to every user of the chosen parishes." placeholder="Select roles" options={roles} disabled={!canWrite} />
          </Grid>
        </FormSection>
        <FormSection id="sectionCircularFiles" title="Files">
          <Grid cols={2}>
          <CircularFileCard circularId={id} circularFile={storedFile} canWrite={canWrite} isPublished={item !== undefined && isPublishedCircular(item.status)} queued={queuedFile} onQueue={queueFile} required={isFileRequired} error={isPublishing ? fileError : undefined} busy={isSubmitting} pageTitle={PAGE_TITLE} />
          <CircularAttachmentsCard circularId={id} attachments={attachmentsOf(files)} canWrite={canWrite} pageTitle={PAGE_TITLE} level="secondary" queued={queuedAttachments} onQueue={setQueuedAttachments} busy={isSubmitting} />
          </Grid>
        </FormSection>
        <FormActions>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveCircular" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelCircular" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={issuerAddOpen}>
        <QuickAddModal open={issuerAddOpen} id="dlgAddCircularIssuer" title="Add Circular Issuer" pageTitle={PAGE_TITLE} label="Circular Issuer" placeholder="Enter circular issuer"
          maxLength={CIRCULAR_SUPPORT_FIELD_LIMITS.issuerName} resolver={zodResolver(circularIssuerSchema)} onSave={(name) => createSupportData.mutateAsync({ supportDataId: CIRCULAR_SUPPORT_LIST.issuer, name })}
          onSaved={issuerAdded} onClose={() => { setIssuerAddOpen(false) }} />
      </Show>
      <Show when={categoryAddOpen}>
        <QuickAddModal open={categoryAddOpen} id="dlgAddCircularCategory" title="Add Circular Category" pageTitle={PAGE_TITLE} label="Circular Category" placeholder="Enter circular category"
          maxLength={CIRCULAR_SUPPORT_FIELD_LIMITS.categoryName} resolver={zodResolver(circularCategorySchema)} onSave={(name) => createSupportData.mutateAsync({ supportDataId: CIRCULAR_SUPPORT_LIST.category, name })}
          onSaved={categoryAdded} onClose={() => { setCategoryAddOpen(false) }} />
      </Show>
    </Stack>
  )
  //#endregion
}
