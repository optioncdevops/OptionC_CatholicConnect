import { Navigate, useLocation, useParams } from 'react-router-dom'

/** A tab address made of letters and hyphens only (`checklist`, `registration-form`): anything else is not redirected. */
const TAB_PATTERN = /^[a-z][a-z-]*$/
/** An event id: digits only. */
const ID_PATTERN = /^\d+$/

/**
 * A bookmarkable event tab address (`/events/203487/checklist`): the event tab pages carry the event as `?eventId=` (so a refresh keeps working), and this route sends the
 * deep link there (`/checklist?eventId=203487`). An address that is not an event id and a tab name goes to the Events list.
 */
export default function EventTabRedirectPage() {
  const { id = '', tab = '' } = useParams()
  const location = useLocation()
  if (!ID_PATTERN.test(id) || !TAB_PATTERN.test(tab)) return <Navigate to="/events" replace />
  return <Navigate to={{ pathname: `/${tab}`, search: `?eventId=${id}`, hash: location.hash }} state={location.state} replace />
}
