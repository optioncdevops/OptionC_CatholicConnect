import { useSession } from '@app/stores/sessionStore'
import { FEEDBACK_ROLES } from '../utils/feedbackUtils'
import FeedbackFormPage from './FeedbackFormPage'
import FeedbackListPage from './FeedbackListPage'

/**
 * `/feedback` is the path of two legacy menus (Admin 211 "Feedback", Donor 307 "Add Feedback"), so it renders by the role of the session: the
 * Admin gets the feedback of his organisation's donors with Reply, every other role Add Feedback with his own Feedback List. The API checks the
 * role again on every call.
 */
export default function FeedbackByRolePage() {
  //#region Hooks
  const user = useSession((state) => state.user)
  //#endregion

  //#region Render
  return user?.roleId === FEEDBACK_ROLES.admin ? <FeedbackListPage /> : <FeedbackFormPage />
  //#endregion
}
