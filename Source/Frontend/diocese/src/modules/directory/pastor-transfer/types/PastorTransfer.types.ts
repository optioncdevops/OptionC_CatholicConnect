import type { PageQuery } from '@app/api/unwrapEnvelope'

/** A pastor, associate pastor or assistant pastor as the transfer list receives him (`PastorTransferSummaryResult`): `yearsInPost` is the API's text for the time in the current post. */
export interface TransferPastor {
  id: number
  firstName: string
  lastName: string | null
  parishId: number | null
  parishName: string | null
  roleId: number
  roleName: string
  /** He is the parish priest of the parish he serves: the grid shows "Parish Priest" as the current role. */
  isParishPriest: boolean
  dateFrom: string | null
  yearsInPost: string
}

/** A parish a person may be transferred to (`PastorTransferParishResult`). */
export interface TransferParish {
  id: number
  name: string
  city: string | null
}

/**
 * One move of a transfer (`PastorTransferMoveDTO`): the person, the parish he goes to and the role he holds there (6 Pastor, 11 Associate Pastor, 12 Assistant Pastor);
 * for role 6, `asParishPriest` says whether he becomes the parish priest (true) or one of the pastors of the parish (false).
 */
export interface PastorTransferMove {
  userId: number
  targetParishId: number
  targetRoleId: number
  asParishPriest: boolean
}

/** What the transfer sends (`PastorTransferDTO`). */
export interface PastorTransferInput {
  moves: PastorTransferMove[]
}

/** The list query of the transfer grid (`PastorTransferQueryDTO`): the paging values plus the optional parish filter. */
export interface PastorTransferQuery extends PageQuery {
  parishId?: number
}

/**
 * What the person chose on one row: the parish and the role as the text of the selects, and where the person is now, so a choice that
 * changes nothing can be left out of the transfer.
 */
export interface TransferChoice {
  parishId: string
  /** The value of the Role select: `parishPriest`, or the role id as text (6 Pastor, 11, 12). */
  roleId: string
  currentParishId: string
  currentRoleId: string
  /** The person's name and where he serves now, kept with the choice so the review can name him after the list has moved to another page. */
  name: string
  currentParishName: string
  currentRoleName: string
}

/** One line of the review before a transfer is sent: who moves, from which parish and role, to which parish and role. */
export interface TransferReviewRow {
  userId: number
  name: string
  fromParish: string
  fromRole: string
  toParish: string
  toRole: string
}
