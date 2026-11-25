import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { isoDatePart } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateMeeting, useMeeting, useMeetingOptions, useUpdateMeeting, useUploadMeetingAttachment } from '../hooks/useMeetings'
import type { MeetingFormValues, MeetingRouteState } from '../types/Meeting.types'
import { MEETING_KINDS, emptyMeeting, meetingListState, meetingStateFrom, toMeetingFormValues, toMeetingInput, toMeetingUpdateInput } from '../utils/meetingUtils'
import { MEETING_FIELD_LIMITS, meetingSchema } from '../validators/Meeting.validator'
import { ActionItemsCard } from './partials/ActionItemsCard'
import { AttachmentsCard } from './partials/AttachmentsCard'

const PAGE_TITLE = 'Meeting Details'

/** Add (`/add-meeting`) and edit (`/edit-meeting`) one meeting; the ministry kind, the ministry and the meeting come in `location.state`. */
export default function MeetingFormPage() {
  const { pathname, state } = useLocation()
  const route = meetingStateFrom(state)
  const isEdit = pathname === '/edit-meeting'
  if (!route || (isEdit && route.id === undefined)) return <Navigate to="/councils" replace />
  return <MeetingForm key={`${pathname}-${route.kind}-${String(route.ministryId)}-${String(route.id ?? 0)}`} route={isEdit ? route : { ...route, id: undefined }} />
}

/**
 * The meeting form (legacy `AddMeeting`): the name, the venue, the attendees, the start (not before the ministry's establishment date) and the end (not
 * before the start), the agenda, the proceedings and the remarks, the action items (each with a responsible active member and a deadline), saved as one JSON
 * body, and the PDF attachments, sent one by one after the meeting is saved. Read only when the role may not write on the ministry page or the ministry is
 * inactive. Cancel and a saved form return to the meetings of the ministry.
 */
function MeetingForm({ route }: { route: MeetingRouteState }) {
  //#region Hooks
  const navigate = useNavigate()
  const { kind, ministryId, id } = route
  const access = useFeatureAccess(MEETING_KINDS[kind].menuPath)
  const options = useMeetingOptions(kind, ministryId)
  const existing = useMeeting(kind, id)
  const create = useCreateMeeting(kind)
  const update = useUpdateMeeting(kind)
  const upload = useUploadMeetingAttachment(kind)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [files, setFiles] = useState<File[]>([])
  //#endregion

  //#region Form
  const establishedOn = isoDatePart(options.data?.ministry.establishedOn)
  const schema = useMemo(() => meetingSchema(establishedOn), [establishedOn])
  const values = useMemo(() => (existing.data ? toMeetingFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<MeetingFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyMeeting(),
    values,
  })
  const canWrite = access.canWrite && options.data?.ministry.isActive === true
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/ministry-meetings', { state: meetingListState(route) }) }

  /** Sends the chosen files one by one to the saved meeting; stops at the first refusal, which keeps the remaining files chosen. */
  const sendFiles = async (meetingId: number): Promise<boolean> => {
    for (const file of files) {
      try {
        notify.result(PAGE_TITLE, await upload.mutateAsync({ meetingId, file }))
        setFiles((current) => current.filter((item) => item !== file))
      } catch (e) {
        notify.failure(PAGE_TITLE, e)
        return false
      }
    }
    return true
  }
  //#endregion

  //#region Handlers
  const handleValid = async (v: MeetingFormValues) => {
    setFormError(undefined)
    try {
      if (id === undefined) {
        const created = await create.mutateAsync(toMeetingInput(ministryId, v))
        notify.result(PAGE_TITLE, created)
        if (await sendFiles(created.data)) goToList()
        else void navigate('/edit-meeting', { state: { ...route, id: created.data }, replace: true })
      } else {
        notify.result(PAGE_TITLE, await update.mutateAsync(toMeetingUpdateInput(id, v)))
        if (await sendFiles(id)) goToList()
      }
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<MeetingFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (options.isLoading || (id !== undefined && existing.isLoading)) return <PageSpinner />
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  const minimum = establishedOn === '' ? undefined : `${establishedOn}T00:00`

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={!options.data.ministry.isActive}>
        <Alert tone="info" title={PAGE_TITLE}>This group is inactive, so its meetings are read only.</Alert>
      </Show>
      <Form id="formMeeting" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionMeeting" title={options.data.ministry.name}>
          <FormGrid>
            <FormTextField control={control} id="txtMeetingName" name="name" label="Meeting Name" required autoFocus placeholder="Enter meeting name" maxLength={MEETING_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtVenue" name="venue" label="Venue" placeholder="Enter venue" maxLength={MEETING_FIELD_LIMITS.venue} />
            <FormTextField control={control} id="txtAttendees" name="attendees" label="Attendees" required inputMode="numeric" placeholder="Enter attendees" maxLength={MEETING_FIELD_LIMITS.attendeesDigits} />
            <FormTextField control={control} id="dtpStartsAt" name="startsAt" label="Start Date And Time" type="datetime-local" required placeholder="Select start date and time" min={minimum} />
            <FormTextField control={control} id="dtpEndsAt" name="endsAt" label="End Date And Time" type="datetime-local" required placeholder="Select end date and time" min={minimum} />
            <FormSpan>
              <FormTextarea control={control} id="txtaAgenda" name="agenda" label="Agenda" placeholder="Enter agenda" rows={4} maxLength={MEETING_FIELD_LIMITS.text} />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaProceedings" name="proceedings" label="Proceedings" placeholder="Enter proceedings" rows={6} maxLength={MEETING_FIELD_LIMITS.text} />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaRemarks" name="remarks" label="Remarks" placeholder="Enter remarks" rows={3} maxLength={MEETING_FIELD_LIMITS.text} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionActionItems" title="Action Items">
          <ActionItemsCard control={control} responsible={options.data.responsible} canWrite={canWrite} pageTitle={PAGE_TITLE} />
        </FormSection>

        <FormSection id="sectionAttachments" title="Attachments">
          <AttachmentsCard kind={kind} meetingId={id} attachments={existing.data?.attachments ?? []} files={files} onFilesChange={setFiles} canWrite={canWrite} pageTitle={PAGE_TITLE} />
        </FormSection>

        <FormActions>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveMeeting" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelMeeting" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
