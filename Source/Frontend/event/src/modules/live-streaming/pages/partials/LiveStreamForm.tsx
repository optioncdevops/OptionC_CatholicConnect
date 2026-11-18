import { useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { isoDatePart } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useCreateLiveStream, useUpdateLiveStream } from '../../hooks/useLiveStreams'
import type { LiveStream, LiveStreamFormValues, LiveStreamList } from '../../types/LiveStream.types'
import { emptyLiveStream, liveStreamListPath, toFormValues, toInput } from '../../utils/liveStreamUtils'
import { LIVE_STREAM_FIELD_LIMITS, liveStreamSchema } from '../../validators/LiveStream.validator'

export interface LiveStreamFormProps {
  eventId: number
  /** The event header: its start and end are the defaults of an add. */
  event: LiveStreamList
  /** The live stream to edit; undefined for an add. */
  stream?: LiveStream
  /** False for a Read Only role, a Completed event or an event that is not online: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The live stream form, one for an add and an edit: title, description, join link (an https address), meeting id, passcode and the start and end (date
 * and time, local to the event). A saved live stream returns to the list. The API checks every rule again (the stream within the start and end of the
 * event, an online event, at most 50 streams).
 */
export function LiveStreamForm({ eventId, event, stream, canChange, pageTitle }: LiveStreamFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateLiveStream()
  const update = useUpdateLiveStream()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<LiveStreamFormValues>({
    resolver: zodResolver(liveStreamSchema),
    defaultValues: stream ? toFormValues(stream) : emptyLiveStream(event),
  })
  const startDate = useWatch({ control, name: 'startDate' })
  //#endregion

  //#region Functions
  const eventStartDate = isoDatePart(event.eventStart)
  const eventEndDate = isoDatePart(event.eventEnd)
  const goToList = () => { void navigate(liveStreamListPath(eventId)) }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Handlers
  const onValid = async (values: LiveStreamFormValues) => {
    setFormError(undefined)
    try {
      if (stream) notify.result(pageTitle, await update.mutateAsync({ eventId, id: stream.id, input: toInput(values) }))
      else notify.result(pageTitle, await create.mutateAsync({ eventId, input: toInput(values) }))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<LiveStreamFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formLiveStream" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtLiveStreamRequiredNote" />
      <FormSection id="sectionLiveStream" title="Live Stream" description="Create the meeting in your meeting tool and paste its join link here; the attendees with a confirmed booking see it in My Events.">
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtLiveStreamTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={LIVE_STREAM_FIELD_LIMITS.title} disabled={!canChange} />
          <FormTextField control={control} id="txtLiveStreamJoinUrl" name="joinUrl" label="Join Link" type="url" required placeholder="Enter join link, starting with https" maxLength={LIVE_STREAM_FIELD_LIMITS.joinUrl} disabled={!canChange} />
          <FormTextField control={control} id="txtLiveStreamMeetingId" name="meetingId" label="Meeting Id" placeholder="Enter meeting id" maxLength={LIVE_STREAM_FIELD_LIMITS.meetingId} disabled={!canChange} />
          <FormTextField control={control} id="txtLiveStreamPasscode" name="passcode" label="Passcode" type="password" placeholder="Enter passcode" hint="Shown to staff and to attendees with a confirmed booking." maxLength={LIVE_STREAM_FIELD_LIMITS.passcode} autoComplete="off" disabled={!canChange} />
          <FormSpan>
            <FormTextarea control={control} id="txtaLiveStreamDescription" name="description" label="Description" placeholder="Enter description" maxLength={LIVE_STREAM_FIELD_LIMITS.description} showCount disabled={!canChange} />
          </FormSpan>
        </FormGrid>
      </FormSection>

      <FormSection id="sectionLiveStreamTimes" title="Start And End" description="In the time zone of the event, within the start and end of the event.">
        <FormGrid cols={4}>
          <FormTextField control={control} id="dtpLiveStreamStartDate" name="startDate" label="Start Date" type="date" required placeholder="Select start date" min={eventStartDate} max={eventEndDate} disabled={!canChange} />
          <FormTextField control={control} id="dtpLiveStreamStartTime" name="startTime" label="Start Time" type="time" required placeholder="Select start time" disabled={!canChange} />
          <FormTextField control={control} id="dtpLiveStreamEndDate" name="endDate" label="End Date" type="date" required placeholder="Select end date" min={startDate || eventStartDate} max={eventEndDate} disabled={!canChange} />
          <FormTextField control={control} id="dtpLiveStreamEndTime" name="endTime" label="End Time" type="time" required placeholder="Select end time" disabled={!canChange} />
        </FormGrid>
      </FormSection>

      <FormActions>
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveLiveStream" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelLiveStream" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardLiveStream" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}
