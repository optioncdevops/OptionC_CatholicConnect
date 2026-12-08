import type { SessionUser } from '@app/types/session'
import type { SeminarySessionUser } from '../types/SignIn.types'

/** The session user of the app from the Seminary API's user: the chosen seminary travels in `dioceseId` / `dioceseName` (0 = none chosen yet). */
export const toSessionUser = (user: SeminarySessionUser): SessionUser => ({
  id: String(user.userId),
  name: `${user.firstName} ${user.lastName}`.trim(),
  email: user.email,
  role: user.roleNames.join(', '),
  dioceseId: user.seminaryId > 0 ? user.seminaryId : undefined,
  dioceseName: user.seminaryId > 0 ? user.seminaryName : undefined,
})

/** The seminary types of the platform (`Seminary.Seminary.SeminaryType`). */
const SEMINARY_TYPE_LABELS: Readonly<Record<number, string>> = Object.freeze({ 1: 'Minor Seminary', 2: 'Major Seminary', 3: 'Religious Seminary' })

/** The label of a seminary type value ('' when unknown). */
export const seminaryTypeLabel = (type: number): string => SEMINARY_TYPE_LABELS[type] ?? ''
