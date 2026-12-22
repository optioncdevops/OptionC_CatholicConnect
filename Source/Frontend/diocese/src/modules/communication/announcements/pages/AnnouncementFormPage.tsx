import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Eye, Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormMultiSelect, FormRequiredNote, FormRichTextEditor, FormSection, FormSpan, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAnnouncement, useAnnouncementOptions, useSaveAnnouncement } from '../hooks/useAnnouncements'
import type { AnnouncementFormValues } from '../types/Announcement.types'
import { ANNOUNCEMENT_PATHS, ANNOUNCEMENT_TITLE, announcementIdFromState, audienceNames, emptyAnnouncement, postsToEveryone, toAnnouncementFormValues, toAnnouncementInput, toAudienceOptions } from '../utils/announcementUtils'
import { AnnouncementPreviewModal } from './partials/AnnouncementPreviewModal'
import { ANNOUNCEMENT_FIELD_LIMITS, announcementSchema } from '../validators/Announcement.validator'

/**
 * Add and edit one announcement (legacy `announcement` add and edit): the title, who it is posted to, the date range and the text. The text is written with the shared rich-text editor (P67); the API keeps only its allow-list of tags and the Parish portal shows it as formatted text.
 * The author is the signed-in user; the server refuses an edit by anyone else.
 */
export default function AnnouncementFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === ANNOUNCEMENT_PATHS.edit
  const id = isEdit ? announcementIdFromState(location.state) : undefined
  const access = useFeatureAccess(ANNOUNCEMENT_PATHS.list)
  const existing = useAnnouncement(id)
  const options = useAnnouncementOptions()
  const save = useSaveAnnouncement(id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [previewOpen, setPreviewOpen] = useState(false)
  // Values that passed the form rules and post to "All": they are saved only after the confirmation.
  const [pendingAll, setPendingAll] = useState<AnnouncementFormValues | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<AnnouncementFormValues>({
    resolver: zodResolver(announcementSchema(!isEdit)),
    defaultValues: emptyAnnouncement(),
    values: existing.data ? toAnnouncementFormValues(existing.data) : undefined,
  })
  const watched = useWatch({ control })
  const dateFrom = watched.dateFrom ?? ''
  //#endregion

  //#region Handlers
  const saveValues = async (values: AnnouncementFormValues) => {
    setFormError(undefined)
    try {
      notify.result(ANNOUNCEMENT_TITLE, await save.mutateAsync(toAnnouncementInput(values)))
      void navigate(ANNOUNCEMENT_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  // Posting to "All" reaches every user of the diocese: it is confirmed first.
  const handleValid = async (values: AnnouncementFormValues) => {
    if (postsToEveryone(values.audienceIds)) {
      setPendingAll(values)
      return
    }
    await saveValues(values)
  }

  const handleConfirmAll = () => {
    if (!pendingAll) return
    const values = pendingAll
    setPendingAll(null)
    void saveValues(values)
  }

  const handleInvalid = (errors: FieldErrors<AnnouncementFormValues>) => {
    notify.error(ANNOUNCEMENT_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={ANNOUNCEMENT_PATHS.list} replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={ANNOUNCEMENT_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={isEdit ? 'Edit Announcement' : 'Add Announcement'} />
      <Form id="formAnnouncement" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={ANNOUNCEMENT_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <Show when={options.error}>
          <Alert tone="danger" title={ANNOUNCEMENT_TITLE}>{errorMessage(options.error)}</Alert>
        </Show>
        <FormSection id="sectionAnnouncementInformation" title="Announcement Details">
          <FormGrid cols={4}>
            <FormTextField id="txtAnnouncementTitle" control={control} name="title" label="Announcement Title" required autoFocus placeholder="Enter announcement title" maxLength={ANNOUNCEMENT_FIELD_LIMITS.title} />
            <FormMultiSelect id="ddlAnnouncementPostTo" control={control} name="audienceIds" label="Post To" required placeholder="Select post to" options={toAudienceOptions(options.data ?? [])} loading={options.isLoading} />
            <FormTextField id="dtpAnnouncementDateFrom" control={control} name="dateFrom" label="Date From" type="date" clearable={false} required placeholder="Select date from" />
            <FormTextField id="dtpAnnouncementDateTo" control={control} name="dateTo" label="Date To" type="date" clearable={false} placeholder="Select date to" min={dateFrom || undefined} />
            <FormSpan>
              <FormRichTextEditor id="txtaAnnouncementContent" control={control} name="content" label="Announcement" required placeholder="Enter announcement" minHeight={260} maxLength={ANNOUNCEMENT_FIELD_LIMITS.contentText} disabled={!access.canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveAnnouncement" type="submit" variant="primary" loading={save.isPending}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={Eye} />} id="btnPreviewAnnouncement" variant="outline" onClick={() => { setPreviewOpen(true) }}>Preview</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelAnnouncement" variant="outline" onClick={() => { void navigate(ANNOUNCEMENT_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
      <AnnouncementPreviewModal
        open={previewOpen}
        title={watched.title ?? ''}
        content={watched.content ?? ''}
        dateFrom={dateFrom}
        dateTo={watched.dateTo ?? ''}
        audiences={audienceNames(options.data ?? [], (watched.audienceIds ?? []).filter((id): id is string => typeof id === 'string'))}
        onClose={() => { setPreviewOpen(false) }}
      />
      <ConfirmDialog
        id="dlgConfirmAnnouncementAll"
        open={pendingAll !== null}
        title="Post To All?"
        message="This announcement will be shown to every user of the diocese. Do you want to post it to All?"
        confirmLabel="Post To All"
        loading={save.isPending}
        onConfirm={handleConfirmAll}
        onCancel={() => { setPendingAll(null) }}
      />
    </Stack>
  )
  //#endregion
}
