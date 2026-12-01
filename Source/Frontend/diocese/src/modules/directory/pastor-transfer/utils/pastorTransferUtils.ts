import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/formControls'
import { emptyToUndefined, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { PastorTransferMove, PastorTransferQuery, TransferChoice, TransferParish, TransferPastor, TransferReviewRow } from '../types/PastorTransfer.types'

/** The route of the transfer screen (rule F-22): one page, no add or edit form. */
export const PASTOR_TRANSFER_PATHS = Object.freeze({ list: '/pastor-transfer' } as const)

/** The role id of a Pastor (`dbo.Role`): the parish priest and the other pastors of a parish both hold it. */
const PASTOR_ROLE_ID = 6

/** The Role select value of the parish priest (role 6 sent with `asParishPriest` true); the other values are the role ids as text. */
export const PARISH_PRIEST_ROLE_VALUE = 'parishPriest'

/** The role a person is shown with when he is the parish priest of his parish. */
export const PARISH_PRIEST_ROLE_NAME = 'Parish Priest'

/**
 * The roles a person may hold in the parish he is moved to, as the Role select offers them: Parish Priest (role 6 as parish priest), Pastor (role 6, one of the pastors
 * of the parish), Associate Pastor and Assistant Pastor.
 */
export const PASTOR_TRANSFER_ROLE_OPTIONS: Option[] = [
  { value: PARISH_PRIEST_ROLE_VALUE, label: PARISH_PRIEST_ROLE_NAME },
  { value: String(PASTOR_ROLE_ID), label: 'Pastor' },
  { value: '11', label: 'Associate Pastor' },
  { value: '12', label: 'Assistant Pastor' },
]

/** The current role of a person as the grid shows it: "Parish Priest" for the parish priest of his parish, otherwise the role name. */
export const pastorRoleText = (pastor: TransferPastor): string => (pastor.isParishPriest ? PARISH_PRIEST_ROLE_NAME : pastor.roleName)

/** The current role of a person as a value of the Role select. */
export const currentRoleValue = (pastor: TransferPastor): string => (pastor.isParishPriest ? PARISH_PRIEST_ROLE_VALUE : String(pastor.roleId))

/** The first option of the Transfer To select: no move for this person. */
/** The row choice that undoes a pending move, and the placeholder of a row that has none. */
export const SAME_PARISH_LABEL = 'Keep Current Parish'
export const NEW_PARISH_PLACEHOLDER = 'Select New Parish'

/** What the review shows for a person who is not posted to a parish now. */
export const NOT_POSTED_LABEL = 'Not Posted'

/** The first option of the parish filter: every parish. */
export const ALL_PARISHES_LABEL = 'All Parishes'

/** The list query of the transfer grid from the table state and the parish filter (`''` = every parish). */
export const toPastorTransferQuery = (state: TableState, parishFilter: string): PastorTransferQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  parishId: toPositiveInt(parishFilter),
})

/** The parishes as select options (the id as text, the label "Name, City"). */
export const toParishOptions = (parishes: readonly TransferParish[]): Option[] => parishes.map((parish) => ({ value: String(parish.id), label: joinFilled([parish.name, parish.city]) }))

/** The full name of a person as the grid shows it. */
export const personName = (pastor: TransferPastor): string => joinFilled([pastor.firstName, pastor.lastName], ' ')

/** The parish a person serves now as the id text of the selects (`''` when he is not posted). */
const currentParishText = (pastor: TransferPastor): string => (pastor.parishId === null ? '' : String(pastor.parishId))

/** The choices of the page, kept across paging, sorting, searching and filtering: the person's id and what was chosen for him. */
export type TransferSelection = ReadonlyMap<number, TransferChoice>

/**
 * The selection after the Transfer To select of one row changed: an empty value (Same As Current Parish) removes the person's choice; a parish adds it
 * with the role he holds now (the Role select is then enabled).
 */
export const withTransferTarget = (selection: TransferSelection, pastor: TransferPastor, parishId: string): TransferSelection => {
  const next = new Map(selection)
  if (parishId === '') next.delete(pastor.id)
  else {
    next.set(pastor.id, {
      parishId,
      roleId: selection.get(pastor.id)?.roleId ?? currentRoleValue(pastor),
      currentParishId: currentParishText(pastor),
      currentRoleId: currentRoleValue(pastor),
      name: personName(pastor),
      currentParishName: pastor.parishName ?? NOT_POSTED_LABEL,
      currentRoleName: pastorRoleText(pastor),
    })
  }
  return next
}

/** The selection after the Role select of one row changed (only a person with a chosen parish has one). */
export const withTransferRole = (selection: TransferSelection, pastor: TransferPastor, roleId: string): TransferSelection => {
  const choice = selection.get(pastor.id)
  if (!choice) return selection
  return new Map(selection).set(pastor.id, { ...choice, roleId })
}

/**
 * The moves of a transfer from the selection: a choice that keeps the person in his parish and role (parish priest or not) changes nothing and is left out.
 * Parish Priest is sent as role 6 with `asParishPriest` true, Pastor as role 6 with false.
 */
export const toTransferMoves = (selection: TransferSelection): PastorTransferMove[] =>
  [...selection.entries()]
    .filter(([, choice]) => choice.parishId !== choice.currentParishId || choice.roleId !== choice.currentRoleId)
    .map(([userId, choice]) => {
      const asParishPriest = choice.roleId === PARISH_PRIEST_ROLE_VALUE
      return { userId, targetParishId: toPositiveInt(choice.parishId) ?? 0, targetRoleId: asParishPriest ? PASTOR_ROLE_ID : toPositiveInt(choice.roleId) ?? 0, asParishPriest }
    })

/** The label of a value of the Role select ("Parish Priest", "Pastor" ...); the value itself when it is not one of the four. */
const roleLabel = (roleId: string): string => PASTOR_TRANSFER_ROLE_OPTIONS.find((option) => option.value === roleId)?.label ?? roleId

/**
 * The lines of the review before a transfer: one per move that changes something (the same people the transfer sends, in the same order), each with
 * the name, the parish and role he serves now and the parish and role he goes to. A parish the options no longer list shows its id.
 */
export const toTransferReviewRows = (selection: TransferSelection, parishOptions: readonly Option[]): TransferReviewRow[] => {
  const parishLabel = new Map(parishOptions.map((option) => [option.value, option.label]))
  return [...selection.entries()]
    .filter(([, choice]) => choice.parishId !== choice.currentParishId || choice.roleId !== choice.currentRoleId)
    .map(([userId, choice]) => ({
      userId,
      name: choice.name,
      fromParish: choice.currentParishName,
      fromRole: choice.currentRoleName,
      toParish: parishLabel.get(choice.parishId) ?? choice.parishId,
      toRole: roleLabel(choice.roleId),
    }))
}
