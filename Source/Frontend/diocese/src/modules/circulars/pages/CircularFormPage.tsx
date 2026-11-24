import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import {
  Form, FormActions, FormGrid, FormMultiSelect, FormRequiredNote, FormRichTextEditor, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormTextarea,
} from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { CircularAttachmentsCard } from '../components/CircularAttachmentsCard'
import { useCircularItem, useCircularOptions, useCreateCircular, useUpdateCircular } from '../hooks/useCircular'
import type { CircularFormValues } from '../types/Circular.types'
import {
  CIRCULARS_PATH, attachmentsOf, circularFileOf, circularIdFromState, emptyCircular, isPublishedCircular, lookupOptions, toCircularFormValues, toCircularInput,
  toCircularUpdateInput,
} from '../utils/circularUtils'
import { CIRCULAR_FIELD_LIMITS, CIRCULAR_FORM_STATUS_OPTIONS, circularSchema } from '../validators/Circular.validator'
import { CircularFileCard } from './partials/CircularFileCard'
import { CircularSupersedesSelect } from './partials/CircularSupersedesSelect'

const PAGE_TITLE = 'Circulars'

/**
 * Add (`/add-circular`) and edit (`/edit-circular`, the id in `location.state`) a circular of the diocese. The first save switches the page to edit mode with the new id,
 * where the circular file and the attachments are sent. Only a circular the API marks `isEditable` can be changed.
 */
export default function CircularFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === '/edit-circular'
  const id = isEdit ? circularIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to={CIRCULARS_PATH} replace />
  return <CircularForm key={`${pathname}-${String(id ?? 0)}`} id={id} />
}

/**
 * The form of one diocese circular: Number (empty: numbered by the server), Title, Issue Date, Issued By, Category, Language, Short Description, Content (rich text),
 * Effective Date, Read-Out Instruction, Supersedes, the acknowledgment (Required, Due Date), then Status (Draft or Published), Featured, Publish At, Expires At and the
 * audience (All Parishes or the chosen Parishes, and the Roles; none means every user). Keyed by the circular, so another starts fresh.
 */
function CircularForm({ id }: { id: number | undefined }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(CIRCULARS_PATH)
  const options = useCircularOptions()
  const existing = useCircularItem(id)
  const create = useCreateCircular()
  const update = useUpdateCircular()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toCircularFormValues(existing.data) : undefined), [existing.data])
  // An upload of the circular file or an attachment refetches the circular; `keepDirtyValues` keeps what was typed and not saved yet.
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<CircularFormValues>({ resolver: zodResolver(circularSchema), defaultValues: emptyCircular(), values, resetOptions: { keepDirtyValues: true } })
  const isAcknowledgmentRequired = useWatch({ control, name: 'isAcknowledgmentRequired' })
  const allParishes = useWatch({ control, name: 'allParishes' })
  const parishes = useMemo(() => lookupOptions(options.data?.parishes ?? []), [options.data])
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  const issuers = useMemo(() => lookupOptions(options.data?.issuers ?? []), [options.data])
  const languages = useMemo(() => lookupOptions(options.data?.languages ?? []), [options.data])
  const roles = useMemo(() => lookupOptions(options.data?.roles ?? []), [options.data])
  const canWrite = access.canWrite && (id === undefined || existing.data?.item.isEditable === true)
  const item = existing.data?.item
  const supersedes = useMemo(() => (item?.supersedesId ? { id: item.supersedesId, circularNumber: item.supersedesNumber ?? '' } : undefined), [item])
  //#endregion

  //#region Functions
  const goToList = () => { void navigate(CIRCULARS_PATH) }
  //#endregion

  //#region Handlers
  const handleValid = async (v: CircularFormValues) => {
    setFormError(undefined)
    try {
      if (id === undefined) {
        const result = await create.mutateAsync(toCircularInput(v))
        notify.result(PAGE_TITLE, result)
        if (typeof result.data === 'number') void navigate('/edit-circular', { state: { id: result.data }, replace: true })
        else goToList()
        return
      }
      notify.result(PAGE_TITLE, await update.mutateAsync(toCircularUpdateInput(id, v)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CircularFormValues>) => {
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
        <Alert tone="info" title={PAGE_TITLE}>This circular is read only for you.</Alert>
      </Show>
      <Form id="formCircular" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionCircular" title="Circular">
          <FormGrid cols={2}>
            <FormTextField control={control} id="txtCircularNumber" name="circularNumber" label="Circular Number" autoFocus placeholder="Enter circular number" hint="Leave empty to number it automatically." maxLength={CIRCULAR_FIELD_LIMITS.circularNumber} disabled={!canWrite} />
            <FormTextField control={control} id="dtpCircularIssueDate" name="issueDate" label="Issue Date" type="date" required placeholder="Select issue date" disabled={!canWrite} />
            <FormSpan>
              <FormTextField control={control} id="txtCircularTitle" name="title" label="Title" required placeholder="Enter title" maxLength={CIRCULAR_FIELD_LIMITS.title} disabled={!canWrite} />
            </FormSpan>
            <FormSelect control={control} id="ddlCircularIssuedBy" name="issuedById" label="Issued By" required placeholder="Select issued by" options={issuers} disabled={!canWrite} />
            <FormSelect control={control} id="ddlCircularCategory" name="categoryId" label="Category" required placeholder="Select category" options={categories} disabled={!canWrite} />
            <FormSelect control={control} id="ddlCircularLanguage" name="languageId" label="Language" placeholder="Select language" options={languages} disabled={!canWrite} />
            <FormTextField control={control} id="dtpCircularEffectiveDate" name="effectiveDate" label="Effective Date" type="date" placeholder="Select effective date" disabled={!canWrite} />
            <FormSpan>
              <FormTextarea control={control} id="txtaCircularShortDescription" name="shortDescription" label="Short Description" required placeholder="Enter short description" rows={3} maxLength={CIRCULAR_FIELD_LIMITS.shortDescription} showCount disabled={!canWrite} />
            </FormSpan>
            <FormSpan>
              <FormRichTextEditor control={control} id="txtaCircularContent" name="content" label="Content" placeholder="Enter content" minHeight={300} disabled={!canWrite} />
            </FormSpan>
            <FormSpan>
              <FormTextField control={control} id="txtCircularReadOutInstruction" name="readOutInstruction" label="Read-Out Instruction" placeholder="Enter read-out instruction" hint="For example: Read at all Masses on 6 December 2026." maxLength={CIRCULAR_FIELD_LIMITS.readOutInstruction} disabled={!canWrite} />
            </FormSpan>
            <FormSpan>
              <CircularSupersedesSelect control={control} circularId={id} current={supersedes} disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionCircularAcknowledgment" title="Acknowledgment">
          <FormGrid cols={2}>
            <FormSwitch control={control} id="chkCircularAcknowledgmentRequired" name="isAcknowledgmentRequired" label="Acknowledgment Required" description="Each target parish acknowledges the circular once for the whole parish." disabled={!canWrite} />
            <Show when={isAcknowledgmentRequired}>
              <FormTextField control={control} id="dtpCircularAcknowledgmentDueDate" name="acknowledgmentDueDate" label="Acknowledgment Due Date" type="date" required placeholder="Select acknowledgment due date" disabled={!canWrite} />
            </Show>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionCircularPublishing" title="Publishing">
          <FormGrid cols={2}>
            <FormSelect control={control} id="ddlCircularStatus" name="status" label="Status" required placeholder="Select status" options={CIRCULAR_FORM_STATUS_OPTIONS} searchable={false} clearable={false} disabled={!canWrite} />
            <FormSwitch control={control} id="chkCircularFeatured" name="isFeatured" label="Featured" description="Mark this circular as featured." disabled={!canWrite} />
            <FormTextField control={control} id="dtpCircularPublishAt" name="publishAt" label="Publish At" type="datetime-local" required placeholder="Select publish at" disabled={!canWrite} />
            <FormTextField control={control} id="dtpCircularExpiresAt" name="expiresAt" label="Expires At" type="datetime-local" placeholder="Select expires at" disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionCircularAudience" title="Audience">
          <FormGrid cols={2}>
            <FormSpan>
              <FormSwitch control={control} id="chkCircularAllParishes" name="allParishes" label="All Parishes" description="Send the circular to every parish of the diocese." disabled={!canWrite} />
            </FormSpan>
            <Show when={!allParishes}>
              <FormSpan>
                <FormMultiSelect control={control} id="ddlCircularParishes" name="parishIds" label="Parishes" required placeholder="Select parishes" options={parishes} disabled={!canWrite} />
              </FormSpan>
            </Show>
            <FormSpan>
              <FormMultiSelect control={control} id="ddlCircularRoles" name="roleIds" label="Roles" hint="Leave empty to show the circular to every user of the chosen parishes." placeholder="Select roles" options={roles} disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormActions variant={id === undefined ? 'bar' : 'inline'}>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveCircular" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelCircular" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={id === undefined && access.canWrite}>
        <Alert tone="info" title={PAGE_TITLE}>Save the circular first to add the circular file and the attachments; a circular can be published only after its file is uploaded.</Alert>
      </Show>
      {id !== undefined && detail
        ? (
            <>
              <CircularFileCard circularId={id} circularFile={circularFileOf(detail.files)} canWrite={canWrite} isPublished={isPublishedCircular(detail.item.status)} pageTitle={PAGE_TITLE} />
              <CircularAttachmentsCard circularId={id} attachments={attachmentsOf(detail.files)} canWrite={canWrite} pageTitle={PAGE_TITLE} />
            </>
          )
        : null}
    </Stack>
  )
  //#endregion
}
