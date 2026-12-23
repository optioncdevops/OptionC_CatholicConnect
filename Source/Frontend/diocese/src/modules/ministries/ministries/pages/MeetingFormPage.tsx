import { useCallback, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { isoDatePart } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useMeeting, useMeetingOptions, useSaveMeeting } from '../hooks/useMeetings'
import type { MeetingActionItemRow, MeetingFormValues } from '../types/Meeting.types'
import type { ActivityLocationState } from '../utils/activityUtils'
import { MEETING_PATHS, MEETING_TITLE, emptyMeeting, meetingStateFromLocation, toMeetingFormValues, toMeetingInput } from '../utils/meetingUtils'
import { MEETING_FIELD_LIMITS, meetingSchema } from '../validators/Meeting.validator'
import { MeetingActionItemsCard } from './partials/MeetingActionItemsCard'
import { MeetingAttachmentsCard } from './partials/MeetingAttachmentsCard'

/**
 * Add and edit the minutes of one meeting of a ministry body (legacy `add-mom-details`): the name, the venue, the attendees, the start and the end, the agenda, the proceedings and the
 * remarks, and the action items (saved together with the meeting). A saved meeting also shows its PDF attachments, which are changed at once and not with Save. The ministry and, on an
 * edit, the meeting come in the router state.
 */
function MeetingForm({ target }: { target: ActivityLocationState }) {
  //#region Hooks
  const { owner, ownerId, id } = target
  const navigate = useNavigate()
  const access = useFeatureAccess(owner.listPath)
  const existing = useMeeting(owner, id)
  const options = useMeetingOptions(owner, ownerId, '')
  const save = useSaveMeeting(owner, ownerId, id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const ministry = existing.data ? { establishedOn: existing.data.ministryEstablishedOn, isActive: existing.data.ministryIsActive } : options.data?.ministry
  const establishedOn = isoDatePart(ministry?.establishedOn)
  const schema = useMemo(() => meetingSchema(establishedOn), [establishedOn])
  const { control, handleSubmit, setValue, formState: { isDirty, isSubmitting } } = useForm<MeetingFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyMeeting(),
    values: existing.data ? toMeetingFormValues(existing.data) : undefined,
  })
  const [actionItems, startDate] = useWatch({ control, name: ['actionItems', 'startDate'] })
  //#endregion

  //#region Functions
  const changeActionItems = useCallback((rows: MeetingActionItemRow[]) => { setValue('actionItems', rows, { shouldDirty: true }) }, [setValue])
  const goBack = () => { void navigate(owner.editPath, { state: { id: ownerId, tab: 'meetings' } }) }
  const canWrite = access.canWrite && (ministry?.isActive ?? true)
  //#endregion

  //#region Handlers
  const handleValid = async (values: MeetingFormValues) => {
    setFormError(undefined)
    try {
      notify.result(MEETING_TITLE, await save.mutateAsync(toMeetingInput(values)))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<MeetingFormValues>) => {
    notify.error(MEETING_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (id !== undefined && existing.isLoading) return <PageSpinner />
  if (id !== undefined && existing.error) return <Alert tone="danger" title={MEETING_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={target.id !== undefined ? 'Edit Meeting' : 'Add Meeting'} />
      <Form id="formMeeting" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={MEETING_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionMeetingInformation" title="Basic Information">
          <FormGrid>
            <FormSpan>
              <FormTextField id="txtMeetingName" control={control} name="name" label="Meeting Name" required autoFocus placeholder="Enter meeting name" maxLength={MEETING_FIELD_LIMITS.name} />
            </FormSpan>
            <FormTextField id="txtMeetingVenue" control={control} name="venue" label="Venue" placeholder="Enter venue" maxLength={MEETING_FIELD_LIMITS.venue} />
            <FormTextField id="txtMeetingAttendees" control={control} name="attendees" label="Attendees" type="number" required placeholder="Enter number of attendees" min={0} max={MEETING_FIELD_LIMITS.attendeesMax} />
            <FormTextField id="dtpMeetingStartDate" control={control} name="startDate" label="Start Date" type="date" wideYearRange required placeholder="Select start date" min={establishedOn || undefined} />
            <FormTextField id="dtpMeetingStartTime" control={control} name="startTime" label="Start Time" type="time" required placeholder="Select start time" />
            <FormTextField id="dtpMeetingEndDate" control={control} name="endDate" label="End Date" type="date" wideYearRange required placeholder="Select end date" min={startDate || undefined} />
            <FormTextField id="dtpMeetingEndTime" control={control} name="endTime" label="End Time" type="time" required placeholder="Select end time" />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionMeetingDetails" title="Agenda, Proceedings And Remarks">
          <FormGrid cols={1}>
            <FormTextarea id="txtaMeetingAgenda" control={control} name="agenda" label="Agenda" placeholder="Enter agenda" rows={4} maxLength={MEETING_FIELD_LIMITS.text} />
            <FormTextarea id="txtaMeetingProceedings" control={control} name="proceedings" label="Proceedings" placeholder="Enter proceedings" rows={4} maxLength={MEETING_FIELD_LIMITS.text} />
            <FormTextarea id="txtaMeetingRemarks" control={control} name="remarks" label="Remarks" placeholder="Enter remarks" rows={3} maxLength={MEETING_FIELD_LIMITS.text} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionMeetingActionItems" title="Action Items">
          <MeetingActionItemsCard owner={owner} ownerId={ownerId} rows={actionItems} onChange={changeActionItems} meetingDay={startDate} canWrite={canWrite} />
        </FormSection>

        <FormSection id="sectionMeetingAttachments" title="Attachments">
          <Show when={existing.data} fallback={<Text id="txtMeetingAttachmentHint" tone="muted">Save the meeting first, then edit it to attach PDF files.</Text>}>
            <MeetingAttachmentsCard owner={owner} meetingId={id ?? 0} attachments={existing.data?.attachments ?? []} pageTitle={MEETING_TITLE} canWrite={canWrite} />
          </Show>
        </FormSection>

        <FormActions>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveMeeting" type="submit" variant="primary" loading={save.isPending}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelMeeting" variant="outline" onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/** The add and edit screen of a meeting (`/add-meeting` and `/edit-meeting`): the ministry and the id come in `location.state`; without them the screen returns to the dashboard. */
export default function MeetingFormPage() {
  const location = useLocation()
  const target = meetingStateFromLocation(location.state)
  const isEdit = location.pathname === MEETING_PATHS.edit
  if (!target || (isEdit && target.id === undefined)) return <Navigate to="/" replace />
  return <MeetingForm key={`${target.owner.key}-${String(target.ownerId)}-${String(target.id ?? 0)}`} target={isEdit ? target : { owner: target.owner, ownerId: target.ownerId }} />
}
