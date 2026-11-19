import { useSession } from '@app/stores/sessionStore'
import { SURVEY_ROLES } from '../utils/surveyUtils'
import DonorSurveyListPage from './DonorSurveyListPage'
import SurveyListPage from './SurveyListPage'

/**
 * `/surveys` is the path of two legacy menus (Admin 212 "Survey Details", Donor 308 "Survey"), so it renders by the role of the session: the
 * Admin gets Survey Details, every other role the donor's answered surveys. The API checks the role again on every call.
 */
export default function SurveysByRolePage() {
  //#region Hooks
  const user = useSession((state) => state.user)
  //#endregion

  //#region Render
  return user?.roleId === SURVEY_ROLES.admin ? <SurveyListPage /> : <DonorSurveyListPage />
  //#endregion
}
