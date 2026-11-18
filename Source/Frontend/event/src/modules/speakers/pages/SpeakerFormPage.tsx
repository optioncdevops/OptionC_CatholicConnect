import { Navigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { SpeakerLockNotice } from '../components/SpeakerLockNotice'
import { useSpeaker, useSpeakerList } from '../hooks/useSpeakers'
import { speakerListPath, toSpeakerFormState, toSpeakerQuery } from '../utils/speakerUtils'
import { SpeakerForm } from './partials/SpeakerForm'
import { EventBand, useRouteIdentity } from '@modules/event-context'

const PAGE_TITLE = 'Speaker Details'

/** The first page of one row: the call only reads the event header (name, Completed, module switch) of the list. */
const HEADER_STATE = { ...INITIAL_TABLE_STATE, pageSize: 1 }

/**
 * Add (`/add-speaker`) and edit (`/edit-speaker`) a speaker of one event; the event and the speaker id travel in the router state (rule F-22),
 * a page opened without them returns to the list. The form is read only (no Save, no logo change) for a Read Only role, a Completed event or an
 * event whose Speakers module is off: the list opens it as View then.
 */
export default function SpeakerFormPage() {
  //#region Hooks
  const access = useFeatureAccess('/speakers')
  const formState = toSpeakerFormState(useRouteIdentity())
  const eventId = formState?.eventId ?? 0
  const header = useSpeakerList(toSpeakerQuery(eventId, HEADER_STATE))
  const existing = useSpeaker(eventId, formState?.id)
  //#endregion

  //#region Render
  if (!formState) return <Navigate to="/speakers" replace />
  if (header.isLoading || existing.isLoading) return <PageSpinner />
  if (header.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(header.error)}</Alert>
  if (existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (!header.data || (formState.id !== undefined && !existing.data)) return <PageSpinner />

  const event = header.data
  const canChange = access.canWrite && !event.isCompleted && event.isModuleEnabled
  if (formState.id === undefined && !canChange) return <Navigate to={speakerListPath(eventId)} replace />
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <EventBand id="txtSpeakerEventName" eventId={eventId} name={event.eventName} />
      <SpeakerLockNotice pageTitle={PAGE_TITLE} isCompleted={event.isCompleted} isModuleEnabled={event.isModuleEnabled} />
      <SpeakerForm key={existing.data?.id ?? 0} eventId={eventId} speaker={existing.data} canChange={canChange} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
