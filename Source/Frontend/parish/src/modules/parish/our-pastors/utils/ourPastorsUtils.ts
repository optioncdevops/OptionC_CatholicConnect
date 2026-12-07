import type { BadgeTone } from '@app/components/ui'
import type { PastorRow } from '../types/OurPastors.types'

/** The role ids of the clergy as `dbo.Role` seeds them: 6 Pastor, 11 Associate Pastor, 12 Assistant Pastor (the parish priest is a role-6 person flagged `isParishPriest`). */
export const PASTOR_ROLE_ID = 6
export const ASSOCIATE_PASTOR_ROLE_ID = 11

/** The badge tone of a clergy member: the parish priest stands out, the pastors next, then the associates, the assistants plain. */
export const clergyRoleTone = (member: Pick<PastorRow, 'roleId' | 'isParishPriest'>): BadgeTone => {
  if (member.isParishPriest) return 'primary'
  if (member.roleId === PASTOR_ROLE_ID) return 'success'
  return member.roleId === ASSOCIATE_PASTOR_ROLE_ID ? 'info' : 'neutral'
}
