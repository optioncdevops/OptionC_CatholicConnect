import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/formControls'
import { emptyToUndefined, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { PastorTransferMove, PastorTransferQuery, TransferChoice, TransferCluster, TransferParish, TransferPastor, TransferReviewRow, TransferTargetType } from '../types/PastorTransfer.types'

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

/**
 * The Type filter of the page (script 857): Parish lists the people who are not posted to a cluster and moves them to a parish; Cluster Parish lists the people posted
 * to a cluster and moves them to a cluster (its main parish, recorded on the cluster).
 */
export const TRANSFER_TYPE_OPTIONS: Option<TransferTargetType>[] = [
  { value: 'parish', label: 'Parish' },
  { value: 'cluster', label: 'Cluster Parish' },
]

/** The Type the page starts with. */
export const DEFAULT_TRANSFER_TYPE: TransferTargetType = 'parish'

/** Reads a value of the Type filter (anything else is Parish). */
export const toTransferType = (value: string | null): TransferTargetType => (value === 'cluster' ? 'cluster' : 'parish')

/** The row choice that undoes a pending move, and the placeholders of a row that has none. */
export const SAME_PARISH_LABEL = 'Keep Current Parish'
export const NEW_PARISH_PLACEHOLDER = 'Select New Parish'
export const NEW_CLUSTER_PLACEHOLDER = 'Select Cluster'

/** What the review shows for a person who is not posted to a parish now. */
export const NOT_POSTED_LABEL = 'Not Posted'

/** The value of each Type the API filters on (`PastorTransferType`: 1 Parish, 2 Cluster). */
const TRANSFER_TYPE_API_VALUE: Readonly<Record<TransferTargetType, number>> = Object.freeze({ parish: 1, cluster: 2 })

/** The list query of the transfer grid from the table state and the Type filter. */
export const toPastorTransferQuery = (state: TableState, transferType: TransferTargetType): PastorTransferQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  transferType: TRANSFER_TYPE_API_VALUE[transferType],
})

/** The parishes as select options (the id as text, the label "Name, City"). */
export const toParishOptions = (parishes: readonly TransferParish[]): Option[] => parishes.map((parish) => ({ value: String(parish.id), label: joinFilled([parish.name, parish.city]) }))

/** The clusters as select options (the id as text, the label "Cluster - Main Parish, City"). */
export const toClusterOptions = (clusters: readonly TransferCluster[]): Option[] =>
  clusters.map((cluster) => ({ value: String(cluster.id), label: joinFilled([cluster.name, joinFilled([cluster.mainParishName, cluster.mainParishCity])], ' - ') }))

/** The full name of a person as the grid shows it. */
export const personName = (pastor: TransferPastor): string => joinFilled([pastor.firstName, pastor.lastName], ' ')

/** Where a person serves now as the grid and the review show it: the parish, with the cluster when he was posted to one ("St. Mary (North Cluster)"). */
export const currentPostText = (pastor: TransferPastor): string => {
  const parish = pastor.parishName ?? NOT_POSTED_LABEL
  return pastor.clusterName ? `${parish} (${pastor.clusterName})` : parish
}

/** The parish a person serves now as the id text of the selects (`''` when he is not posted). */
const currentParishText = (pastor: TransferPastor): string => (pastor.parishId === null ? '' : String(pastor.parishId))

/** The choices of the page, kept across paging, sorting, searching and filtering: the person's id and what was chosen for him. */
export type TransferSelection = ReadonlyMap<number, TransferChoice>

/**
 * The Transfer To options of one row: the parishes (or clusters) without the one the person serves now, so he cannot be "moved" to where he already is
 * (Keep Current Parish leaves him there).
 */
export const toRowTargetOptions = (pastor: TransferPastor, type: TransferTargetType, parishOptions: readonly Option[], clusterOptions: readonly Option[]): Option[] => {
  const current = type === 'cluster' ? (pastor.clusterId === null ? '' : String(pastor.clusterId)) : currentParishText(pastor)
  return (type === 'cluster' ? clusterOptions : parishOptions).filter((option) => option.value !== current)
}

/** Whether another person of the selection is already going to the parish as its parish priest. */
const isParishPriestTaken = (selection: TransferSelection, parishId: string, userId: number): boolean =>
  [...selection.entries()].some(([otherId, choice]) => otherId !== userId && choice.parishId === parishId && choice.roleId === PARISH_PRIEST_ROLE_VALUE)

/** The Role options of one row: Parish Priest is left out when another person of the selection already goes to the same parish as its parish priest. */
export const toRowRoleOptions = (selection: TransferSelection, pastor: TransferPastor): Option[] => {
  const choice = selection.get(pastor.id)
  return choice && isParishPriestTaken(selection, choice.parishId, pastor.id)
    ? PASTOR_TRANSFER_ROLE_OPTIONS.filter((option) => option.value !== PARISH_PRIEST_ROLE_VALUE)
    : PASTOR_TRANSFER_ROLE_OPTIONS
}

/**
 * The selection after the Transfer To select of one row changed: an empty value (Keep Current Parish) removes the person's choice; a parish or a cluster adds it
 * with the role he holds now (the Role select is then enabled), or Pastor when that role is Parish Priest and another person already goes to the same parish as its
 * parish priest. A cluster sends him to its main parish; a cluster the list no longer holds is ignored.
 */
export const withTransferTarget = (selection: TransferSelection, pastor: TransferPastor, type: TransferTargetType, targetId: string, clusters: readonly TransferCluster[]): TransferSelection => {
  const next = new Map(selection)
  const cluster = type === 'cluster' ? clusters.find((item) => String(item.id) === targetId) : undefined
  if (targetId === '' || (type === 'cluster' && !cluster)) next.delete(pastor.id)
  else {
    const parishId = cluster ? String(cluster.mainParishId) : targetId
    const wantedRole = selection.get(pastor.id)?.roleId ?? currentRoleValue(pastor)
    next.set(pastor.id, {
      type,
      targetId,
      parishId,
      clusterId: cluster ? String(cluster.id) : '',
      roleId: wantedRole === PARISH_PRIEST_ROLE_VALUE && isParishPriestTaken(selection, parishId, pastor.id) ? String(PASTOR_ROLE_ID) : wantedRole,
      currentParishId: currentParishText(pastor),
      currentClusterId: pastor.clusterId === null ? '' : String(pastor.clusterId),
      currentRoleId: currentRoleValue(pastor),
      name: personName(pastor),
      currentParishName: currentPostText(pastor),
      currentRoleName: pastorRoleText(pastor),
    })
  }
  return next
}

/** The selection after the Role select of one row changed (only a person with a chosen target has one). */
export const withTransferRole = (selection: TransferSelection, pastor: TransferPastor, roleId: string): TransferSelection => {
  const choice = selection.get(pastor.id)
  if (!choice) return selection
  return new Map(selection).set(pastor.id, { ...choice, roleId })
}

/** A choice that keeps the person where he is (same parish, same cluster or none, same role) changes nothing. */
const changesSomething = (choice: TransferChoice): boolean =>
  choice.parishId !== choice.currentParishId || choice.clusterId !== choice.currentClusterId || choice.roleId !== choice.currentRoleId

/**
 * The moves of a transfer from the selection: a choice that changes nothing is left out. Parish Priest is sent as role 6 with `asParishPriest` true, Pastor as
 * role 6 with false; a cluster move also sends the cluster.
 */
export const toTransferMoves = (selection: TransferSelection): PastorTransferMove[] =>
  [...selection.entries()]
    .filter(([, choice]) => changesSomething(choice))
    .map(([userId, choice]) => {
      const asParishPriest = choice.roleId === PARISH_PRIEST_ROLE_VALUE
      const clusterId = toPositiveInt(choice.clusterId)
      return {
        userId,
        targetParishId: toPositiveInt(choice.parishId) ?? 0,
        targetRoleId: asParishPriest ? PASTOR_ROLE_ID : toPositiveInt(choice.roleId) ?? 0,
        asParishPriest,
        ...(clusterId === undefined ? {} : { targetClusterId: clusterId }),
      }
    })

/** The label of a value of the Role select ("Parish Priest", "Pastor" ...); the value itself when it is not one of the four. */
const roleLabel = (roleId: string): string => PASTOR_TRANSFER_ROLE_OPTIONS.find((option) => option.value === roleId)?.label ?? roleId

/**
 * The lines of the review before a transfer: one per move that changes something (the same people the transfer sends, in the same order), each with
 * the name, the parish and role he serves now and the parish or cluster and role he goes to. A target the options no longer list shows its id.
 */
export const toTransferReviewRows = (selection: TransferSelection, parishOptions: readonly Option[], clusterOptions: readonly Option[]): TransferReviewRow[] => {
  const parishLabel = new Map(parishOptions.map((option) => [option.value, option.label]))
  const clusterLabel = new Map(clusterOptions.map((option) => [option.value, `Cluster: ${option.label}`]))
  return [...selection.entries()]
    .filter(([, choice]) => changesSomething(choice))
    .map(([userId, choice]) => ({
      userId,
      name: choice.name,
      fromParish: choice.currentParishName,
      fromRole: choice.currentRoleName,
      toParish: (choice.type === 'cluster' ? clusterLabel.get(choice.targetId) : parishLabel.get(choice.targetId)) ?? choice.targetId,
      toRole: roleLabel(choice.roleId),
    }))
}
