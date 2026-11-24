import { ApiError } from '@app/config/httpClient'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDashboardSchools } from './useDashboard'

/** The menu route of the Catholic Schools page: only a role that may read it sees the Schools card. */
const CATHOLIC_SCHOOLS_PATH = '/catholic-schools'

/** The answer of a diocese that is not linked to the school system (the card is then left out). */
const NOT_LINKED_STATUS = 409

/**
 * The Schools card of the dashboard: its query and whether it is shown at all (a role that may not read the Catholic Schools, or a diocese that is not linked to the school
 * system, has no card). It is shown while the figures load, so the cards beside it do not jump when they arrive.
 */
export const useDashboardSchoolsCard = () => {
  const access = useFeatureAccess(CATHOLIC_SCHOOLS_PATH)
  const schools = useDashboardSchools(access.canRead)
  const notLinked = schools.error instanceof ApiError && schools.error.status === NOT_LINKED_STATUS
  return { visible: access.canRead && !notLinked, schools }
}