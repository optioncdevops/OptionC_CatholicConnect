import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { usePrayerRequests } from '@modules/communication/prayer-requests/hooks/usePrayerRequests'
import { INITIAL_PRAYER_FILTERS, PRAYER_STATUS, toPrayerRequestQuery } from '@modules/communication/prayer-requests/utils/prayerRequestUtils'
import { toRegistrationQuery, toSacramentApplicationQuery, toSacramentRequestQuery } from '../utils/registrationUtils'
import { useRegistrations } from './useRegistrations'
import { useSacramentApplications } from './useSacramentApplications'
import { useSacramentRequests } from './useSacramentRequests'

/** The status of a request that waits for a decision, the same code in the registrations, register requests and sacrament applications. */
const WAITING = '1'

/** One row is enough: only the total count of the list is read. */
const COUNT_STATE = { ...INITIAL_TABLE_STATE, pageSize: 1 }

/**
 * How many requests wait in each queue of Registrations (undefined while loading). The keys are under each list's own key, so a decision refreshes the
 * figures with the grids. The prayer count is asked only for a role with a right on Prayer Requests.
 */
export function useRegistrationQueues(canReadPrayer: boolean) {
  const families = useRegistrations(toRegistrationQuery(COUNT_STATE, 1, WAITING))
  const members = useRegistrations(toRegistrationQuery(COUNT_STATE, 2, WAITING))
  const sacraments = useSacramentRequests(toSacramentRequestQuery(COUNT_STATE, null, WAITING))
  const applications = useSacramentApplications(toSacramentApplicationQuery(COUNT_STATE, null, WAITING))
  const prayer = usePrayerRequests(toPrayerRequestQuery(COUNT_STATE, { ...INITIAL_PRAYER_FILTERS, status: String(PRAYER_STATUS.pending) }), canReadPrayer)
  return {
    families: families.data?.totalCount,
    members: members.data?.totalCount,
    sacraments: sacraments.data?.totalCount,
    applications: applications.data?.totalCount,
    prayer: prayer.data?.totalCount,
  }
}
