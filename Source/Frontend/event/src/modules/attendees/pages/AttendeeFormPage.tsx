import { Navigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { AttendeeLockNotice } from '../components/AttendeeLockNotice'
import { useAttendeeDetail } from '../hooks/useAttendees'
import { attendeeListPath, toAttendeeFormState } from '../utils/attendeeUtils'
import { AttendeeForm } from './partials/AttendeeForm'
import { EventBand, useRouteIdentity } from '@modules/event-context'

const PAGE_TITLE = 'Attendee Details'

/**
 * Add (`/add-attendee`) and edit (`/edit-attendee`) an attendee of one event; the event and the attendee id travel in the router state (rule
 * F-22), a page opened without them returns to the list. One call (`GetAttendeeById`, id 0 for an add) gives the form its tickets and
 * questions. The form is read only (no Save) for a Read Only role or a Completed event: the list opens it as View then.
 */
export default function AttendeeFormPage() {
  //#region Hooks
  const access = useFeatureAccess('/attendees')
  const formState = toAttendeeFormState(useRouteIdentity())
  const eventId = formState?.eventId ?? 0
  const detail = useAttendeeDetail(eventId, formState ? (formState.id ?? 0) : undefined)
  //#endregion

  //#region Render
  if (!formState) return <Navigate to="/attendees" replace />
  if (detail.isLoading) return <PageSpinner />
  if (detail.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(detail.error)}</Alert>
  if (!detail.data) return <PageSpinner />

  const data = detail.data
  const canChange = access.canWrite && !data.isCompleted
  if (formState.id === undefined && !canChange) return <Navigate to={attendeeListPath(eventId)} replace />
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <EventBand id="txtAttendeeEventName" eventId={eventId} name={data.eventName} />
      <AttendeeLockNotice pageTitle={PAGE_TITLE} isCompleted={data.isCompleted} />
      <AttendeeForm key={data.attendee?.id ?? 0} eventId={eventId} detail={data} canChange={canChange} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
