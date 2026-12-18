import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormMultiSelect, FormRequiredNote, FormRichTextEditor, FormSection, FormSpan, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAnnouncement, useAnnouncementOptions, useCreateAnnouncement, useUpdateAnnouncement } from '../hooks/useAnnouncements'
import type { AnnouncementFormValues } from '../types/Announcement.types'
import { announcementIdFromState, announcementPrefillFromState, audienceOptions, emptyAnnouncement, toAnnouncementFormValues, toAnnouncementInput, toAnnouncementUpdateInput } from '../utils/announcementUtils'
import { ANNOUNCEMENT_FIELD_LIMITS, announcementSchema } from '../validators/Announcement.validator'

const PAGE_TITLE = 'Announcement Details'

/**
 * Add (`/add-announcement`) and edit (`/edit-announcement`, the id in `location.state`) an announcement (legacy `AddAnnouncement`): Post To (All, Family Head,
 * Ministries Head or a role of the parish), the title, Date From, Date To (optional) and the text (rich text, sanitised by the API, P56). Only the author or the Pastor may edit (the API refuses
 * the others). Cancel and a saved form return to the list.
 */
export default function AnnouncementFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/announcements')
  const isEdit = location.pathname === '/edit-announcement'
  const id = isEdit ? announcementIdFromState(location.state) : undefined
  const options = useAnnouncementOptions()
  const existing = useAnnouncement(id)
  const create = useCreateAnnouncement()
  const update = useUpdateAnnouncement()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toAnnouncementFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<AnnouncementFormValues>({
    resolver: zodResolver(announcementSchema),
    defaultValues: isEdit ? emptyAnnouncement() : announcementPrefillFromState(location.state),
    values,
  })
  const audiences = useMemo(() => audienceOptions(options.data ?? []), [options.data])
  const canWrite = access.canWrite && (id === undefined || existing.data?.canEdit === true)
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/announcements') }
  //#endregion

  //#region Handlers
  const handleValid = async (v: AnnouncementFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toAnnouncementInput(v)) : await update.mutateAsync(toAnnouncementUpdateInput(id, v)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AnnouncementFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  // A new announcement needs the write right; a reader who types the address goes back to the list (the API refuses the save as well).
  if (!isEdit && !access.canWrite) return <Navigate to="/announcements" replace />
  if (isEdit && id === undefined) return <Navigate to="/announcements" replace />
  if (options.isLoading || (isEdit && existing.isLoading)) return <PageSpinner />
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  if (isEdit && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form note={isEdit && !canWrite ? <Alert tone="info" title={PAGE_TITLE}>Only the author or the pastor can change this announcement.</Alert> : undefined} id="formAnnouncement" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionAnnouncement" title="Announcement">
          <FormGrid cols={4}>
            <FormMultiSelect control={control} id="ddlPostTo" name="audienceIds" label="Post To" required placeholder="Select post to" options={audiences} disabled={!canWrite} />
            <FormTextField control={control} id="txtAnnouncementTitle" name="title" label="Announcement Title" required autoFocus placeholder="Enter announcement title" maxLength={ANNOUNCEMENT_FIELD_LIMITS.title} disabled={!canWrite} />
            <FormTextField control={control} id="dtpDateFrom" name="dateFrom" label="Date From" type="date" clearable={false} required placeholder="Select date from" disabled={!canWrite} />
            <FormTextField control={control} id="dtpDateTo" name="dateTo" label="Date To" type="date" clearable={false} placeholder="Select date to" disabled={!canWrite} />
            <FormSpan>
              <FormRichTextEditor control={control} id="txtaAnnouncement" name="content" label="Announcement" required placeholder="Enter announcement" minHeight={260} disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormActions>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveAnnouncement" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelAnnouncement" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}