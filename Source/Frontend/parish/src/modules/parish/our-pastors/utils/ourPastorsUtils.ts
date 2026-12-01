import type { BadgeTone } from '@app/components/ui'

/** The role ids of the clergy as `dbo.Role` seeds them: 6 Pastor, 11 Associate Pastor, 12 Assistant Pastor. */
export const PASTOR_ROLE_ID = 6
export const ASSOCIATE_PASTOR_ROLE_ID = 11

/** The badge tone of a clergy role: the pastor stands out, the associates next, the assistants plain. */
export const clergyRoleTone = (roleId: number): BadgeTone => {
  if (roleId === PASTOR_ROLE_ID) return 'primary'
  return roleId === ASSOCIATE_PASTOR_ROLE_ID ? 'info' : 'neutral'
}
