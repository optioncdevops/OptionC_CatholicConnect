import { useSession } from '@app/stores/sessionStore'
import { isMemberRole } from '../utils/dashboardRole'
import { MemberDashboard } from './MemberDashboard'
import { PastorDashboard } from './PastorDashboard'

/**
 * The Dashboard route: the entry that picks the dashboard of the signed-in role. The system Member role gets the Member Dashboard (spiritual and parish life, read-only); every other role keeps the
 * Pastor (administrative) dashboard. The role is the session's active role id (it follows a role switch), never the menu; the API still checks every right of every request.
 */
export default function DashboardPage() {
  const roleId = useSession((state) => state.user?.roleId)
  return isMemberRole(roleId) ? <MemberDashboard /> : <PastorDashboard />
}
