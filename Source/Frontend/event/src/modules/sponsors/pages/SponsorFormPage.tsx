import { Navigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { SponsorLockNotice } from '../components/SponsorLockNotice'
import { useSponsor, useSponsorList } from '../hooks/useSponsors'
import { sponsorListPath, toSponsorFormState, toSponsorQuery } from '../utils/sponsorUtils'
import { SponsorForm } from './partials/SponsorForm'
import { EventBand, useRouteIdentity } from '@modules/event-context'

const PAGE_TITLE = 'Sponsor Details'

/** The first page of one row: the call only reads the event header (name, Completed, module switch) of the list. */
const HEADER_STATE = { ...INITIAL_TABLE_STATE, pageSize: 1 }

/**
 * Add (`/add-sponsor`) and edit (`/edit-sponsor`) a sponsor of one event; the event and the sponsor id travel in the router state (rule F-22),
 * a page opened without them returns to the list. The form is read only (no Save, no logo change) for a Read Only role, a Completed event or an
 * event whose Sponsors module is off: the list opens it as View then.
 */
export default function SponsorFormPage() {
  //#region Hooks
  const access = useFeatureAccess('/sponsors')
  const formState = toSponsorFormState(useRouteIdentity())
  const eventId = formState?.eventId ?? 0
  const header = useSponsorList(toSponsorQuery(eventId, HEADER_STATE))
  const existing = useSponsor(eventId, formState?.id)
  //#endregion

  //#region Render
  if (!formState) return <Navigate to="/sponsors" replace />
  if (header.isLoading || existing.isLoading) return <PageSpinner />
  if (header.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(header.error)}</Alert>
  if (existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (!header.data || (formState.id !== undefined && !existing.data)) return <PageSpinner />

  const event = header.data
  const canChange = access.canWrite && !event.isCompleted && event.isModuleEnabled
  if (formState.id === undefined && !canChange) return <Navigate to={sponsorListPath(eventId)} replace />
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <EventBand id="txtSponsorEventName" eventId={eventId} name={event.eventName} />
      <SponsorLockNotice pageTitle={PAGE_TITLE} isCompleted={event.isCompleted} isModuleEnabled={event.isModuleEnabled} />
      <SponsorForm key={existing.data?.id ?? 0} eventId={eventId} sponsor={existing.data} canChange={canChange} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
