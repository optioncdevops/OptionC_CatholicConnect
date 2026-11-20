import { Navigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack, Text } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { LiveStreamLockNotice } from '../components/LiveStreamLockNotice'
import { useLiveStream, useLiveStreamList } from '../hooks/useLiveStreams'
import { liveStreamListPath, toLiveStreamFormState } from '../utils/liveStreamUtils'
import { LiveStreamForm } from './partials/LiveStreamForm'
import { EventBand, useRouteIdentity } from '@modules/event-context'

const PAGE_TITLE = 'Live Stream Details'

/**
 * Add (`/add-live-stream`) and edit (`/edit-live-stream`) a live stream of one event; the event and the live stream id travel in the router state (rule
 * F-22), a page opened without them returns to the list. The form is read only (no Save) for a Read Only role, a Completed event or an event that is not
 * online: the list opens it as View then.
 */
export default function LiveStreamFormPage() {
  //#region Hooks
  const access = useFeatureAccess('/live-streaming')
  const formState = toLiveStreamFormState(useRouteIdentity())
  const eventId = formState?.eventId ?? 0
  const header = useLiveStreamList(eventId)
  const existing = useLiveStream(eventId, formState?.id)
  //#endregion

  //#region Render
  if (!formState) return <Navigate to="/live-streaming" replace />
  if (header.isLoading || existing.isLoading) return <PageSpinner />
  if (header.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(header.error)}</Alert>
  if (existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (!header.data || (formState.id !== undefined && !existing.data)) return <PageSpinner />

  const event = header.data
  const canChange = access.canWrite && !event.isCompleted && event.isOnline
  if (formState.id === undefined && !canChange) return <Navigate to={liveStreamListPath(eventId)} replace />
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <EventBand id="txtLiveStreamEventName" eventId={eventId} name={event.eventName} />
      <Text id="txtLiveStreamTimeZone" tone="muted">{`Times are in the time zone of the event: ${event.timeZoneId}.`}</Text>
      <LiveStreamLockNotice pageTitle={PAGE_TITLE} isCompleted={event.isCompleted} isOnline={event.isOnline} />
      <LiveStreamForm key={existing.data?.id ?? 0} eventId={eventId} event={event} stream={existing.data} canChange={canChange} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
