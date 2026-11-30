import { useSession } from '@app/stores/sessionStore'
import { EVENT_ROLES } from '../utils/donorEventUtils'
import DonorEventsPage from './DonorEventsPage'
import EventListPage from './EventListPage'

/**
 * `/events` is the path of two legacy menus (Admin 205 "Event Details", Donor 306 "Events"), so it renders by the role of the session: the
 * Admin gets the event list of his organisation, every other role the donor event cards. The API checks the role again on every call.
 */
export default function EventsByRolePage() {
  //#region Hooks
  const user = useSession((state) => state.user)
  //#endregion

  //#region Render
  return user?.roleId === EVENT_ROLES.admin ? <EventListPage /> : <DonorEventsPage />
  //#endregion
}
