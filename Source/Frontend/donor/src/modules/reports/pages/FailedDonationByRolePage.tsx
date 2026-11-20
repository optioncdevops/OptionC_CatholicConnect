import { Outlet } from 'react-router-dom'
import { useSession } from '@app/stores/sessionStore'
import { REPORT_ROLES } from '../utils/reportUtils'
import FailedDonationReportPage from './FailedDonationReportPage'

/**
 * `/failed-donation` is the path of two legacy menus (Admin 219 "Failed Donation", Donor 315 "Failed Donations"), so it renders by the role of
 * the session: the Admin gets the Failed Donations report; every other role gets the route's child, the donor's own Failed Donations page of
 * the `giving` module (phase 3), which the router nests under this route (a module never imports another one). The API checks the role again
 * on every call.
 */
export default function FailedDonationByRolePage() {
  //#region Hooks
  const user = useSession((state) => state.user)
  //#endregion

  //#region Render
  return user?.roleId === REPORT_ROLES.admin ? <FailedDonationReportPage /> : <Outlet />
  //#endregion
}
