import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { INSTITUTION_REPORT_PATH } from '../utils/dashboardUtils'
import { useDashboardInstitutions } from './useDashboard'

/**
 * The Institutions card of the dashboard (Institutions phase IN4): its query and whether it is shown at all. Only a role that may read the Institution Report (feature 128) sees
 * the card, and only then are the counts asked for.
 */
export const useDashboardInstitutionsCard = () => {
  const access = useFeatureAccess(INSTITUTION_REPORT_PATH)
  const institutions = useDashboardInstitutions(access.canRead)
  return { visible: access.canRead, institutions }
}
