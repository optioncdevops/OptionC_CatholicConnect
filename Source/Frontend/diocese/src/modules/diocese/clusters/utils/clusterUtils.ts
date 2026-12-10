import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Cluster, ClusterFormValues, ClusterInput, ClusterParishOption, ClusterPastorOption, ClusterQuery } from '../types/Cluster.types'

/** The routes of the cluster screens (rule F-22): the list, and the add and edit form (the id travels in `location.state`). */
export const CLUSTER_PATHS = Object.freeze({
  list: '/clusters',
  add: '/add-cluster',
  edit: '/edit-cluster',
} as const)

/** The id an edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const clusterIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The list query from the table state and the chosen parish filter (`null` = all parishes). */
export const toClusterQuery = (state: TableState, parishId: string | null): ClusterQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  parishId: toPositiveInt(parishId),
})

/** Every parish of the diocese as filter options. */
export const toParishFilterOptions = (parishes: readonly ClusterParishOption[]) => parishes.map((parish) => ({ value: idToText(parish.id), label: parish.name }))

/**
 * The Parishes options of the form: only the parishes without a parish priest (script 857) and the parishes of the cluster being edited; a parish already in another
 * cluster is shown but cannot be chosen (one cluster per parish). The server refuses the others.
 */
export const toParishOptions = (parishes: readonly ClusterParishOption[], clusterId: number | undefined) =>
  parishes
    .filter((parish) => !parish.hasParishPriest || (clusterId !== undefined && parish.clusterId === clusterId))
    .map((parish) => ({ value: idToText(parish.id), label: parish.name, disabled: parish.clusterId !== null && parish.clusterId !== clusterId }))

/** The Parish Priest options: the pastors who serve no parish, and the parish priest of the cluster being edited (script 857). */
export const toPastorOptions = (pastors: readonly ClusterPastorOption[], clusterId: number | undefined) =>
  pastors.filter((pastor) => pastor.clusterId === null || (clusterId !== undefined && pastor.clusterId === clusterId)).map((pastor) => ({ value: idToText(pastor.id), label: pastor.name }))

/** The Main Parish options: only the parishes chosen in the Parishes field, in the order of the parish list. */
export const toMainParishOptions = (parishes: readonly ClusterParishOption[], parishIds: readonly string[]) =>
  parishes.filter((parish) => parishIds.includes(idToText(parish.id))).map((parish) => ({ value: idToText(parish.id), label: parish.name }))

export const emptyCluster = (): ClusterFormValues => ({ code: '', name: '', parishIds: [], mainParishId: '', pastorId: '', notes: '' })

/** Fills the edit form from the API record: the ids become text. */
export const toFormValues = (c: Cluster): ClusterFormValues => ({
  code: c.code,
  name: c.name,
  parishIds: c.parishes.map((parish) => idToText(parish.parishId)),
  mainParishId: idToText(c.mainParishId),
  pastorId: idToText(c.pastorId),
  notes: c.notes ?? '',
})

/** The body of an add or update call; the code is sent only on an add (an update never changes it). */
export const toInput = (v: ClusterFormValues, isNew: boolean): ClusterInput => ({
  name: v.name.trim(),
  parishIds: v.parishIds.map((id) => toPositiveInt(id) ?? 0),
  mainParishId: toPositiveInt(v.mainParishId) ?? 0,
  notes: emptyToUndefined(v.notes) ?? null,
  pastorId: toPositiveInt(v.pastorId) ?? null,
  ...(isNew ? { code: emptyToUndefined(v.code) ?? null } : {}),
})
