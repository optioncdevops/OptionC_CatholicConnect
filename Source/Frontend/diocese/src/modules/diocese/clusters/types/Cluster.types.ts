import type { PageQuery } from '@app/api/unwrapEnvelope'

/** A parish of the cluster form lists (`ClusterParishOptionResult`): "Name (City)", the live cluster it is already in, if any, and whether it has a parish priest. */
export interface ClusterParishOption {
  id: number
  name: string
  clusterId: number | null
  hasParishPriest: boolean
}

/** A pastor of the Parish Priest field (`ClusterPastorOptionResult`): a free pastor (`clusterId` null) or the parish priest of that cluster. */
export interface ClusterPastorOption {
  id: number
  name: string
  clusterId: number | null
}

/** A cluster as the list shows it (`ClusterSummaryResult`). */
export interface ClusterSummary {
  id: number
  code: string
  name: string
  mainParishId: number
  mainParishName: string
  parishCount: number
  parishNames: string | null
  priestName: string | null
}

/** A parish of one cluster (`ClusterParishResult`): the main parish first. */
export interface ClusterParish {
  parishId: number
  parishName: string
  city: string | null
  isMainParish: boolean
}

/** A priest serving the cluster now (`ClusterClergyResult`). */
export interface ClusterClergy {
  userId: number
  name: string
  roleId: number
  roleName: string
  dateFrom: string
}

/** A cluster with every field of the edit form and the clergy serving it (`ClusterResult`). */
export interface Cluster {
  id: number
  code: string
  name: string
  mainParishId: number
  mainParishName: string
  notes: string | null
  pastorId: number | null
  pastorName: string | null
  parishes: ClusterParish[]
  clergy: ClusterClergy[]
}

/** The lists of the cluster form and list filter (`ClusterOptionsResult`) and whether the server generates the Id. */
export interface ClusterOptions {
  isAutoCode: boolean
  prefix: string | null
  parishes: ClusterParishOption[]
  pastors: ClusterPastorOption[]
}

/** What the cluster form sends (`ClusterDTO` / `ClusterUpdateDTO`); the code only on an add, the id only on an update. */
export interface ClusterInput {
  name: string
  parishIds: number[]
  mainParishId: number
  notes: string | null
  pastorId: number | null
  code?: string | null
}

/** The list query of the cluster list (`ClusterQueryDTO`): the shared paging plus an optional parish. */
export interface ClusterQuery extends PageQuery {
  parishId?: number
}

/** The values of the cluster form: ids as text for the selects. */
export interface ClusterFormValues {
  code: string
  name: string
  parishIds: string[]
  mainParishId: string
  pastorId: string
  notes: string
}
