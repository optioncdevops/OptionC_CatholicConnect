import type { PastorTransferMove } from '../types/PastorTransfer.types'

/*
 * Rules of the Pastor Transfer page: a preview of the API validators (`PastorTransferDTOValidator`) with the same limit and the same rules; the procedure
 * `Diocese.usp_PastorTransfer_Manage` stays authoritative (it also checks that every person and parish belongs to the diocese).
 */

/** Limits of a transfer; the API validator and the procedure are authoritative. */
export const PASTOR_TRANSFER_LIMITS = Object.freeze({ maxMoves: 200, pastorRoleId: 6 } as const)

/** The texts of the preview rules: Title Case sentences, the same as the server's. */
export const PASTOR_TRANSFER_MESSAGES = Object.freeze({
  noneSelected: 'Select At Least One Pastor To Transfer.',
  tooMany: 'A Transfer Can Hold At Most 200 Pastors.',
  pastorConflict: 'Only One Parish Priest Can Be Assigned To A Parish.',
} as const)

/** The first problem of a transfer, or `undefined` when it may be sent: at least one move, at most 200, and not two parish priests (role 6 as parish priest) for one parish. */
export const validatePastorTransfer = (moves: readonly PastorTransferMove[]): string | undefined => {
  if (moves.length === 0) return PASTOR_TRANSFER_MESSAGES.noneSelected
  if (moves.length > PASTOR_TRANSFER_LIMITS.maxMoves) return PASTOR_TRANSFER_MESSAGES.tooMany
  const pastorParishes = moves.filter((move) => move.targetRoleId === PASTOR_TRANSFER_LIMITS.pastorRoleId && move.asParishPriest).map((move) => move.targetParishId)
  return new Set(pastorParishes).size === pastorParishes.length ? undefined : PASTOR_TRANSFER_MESSAGES.pastorConflict
}
