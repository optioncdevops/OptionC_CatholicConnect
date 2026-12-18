import { z } from 'zod'

/*
 * Form rules of the cluster screens: a preview of the API validators (`ClusterDTOValidator`, `ClusterUpdateDTOValidator`, authoritative). Whether the Id is
 * required depends on the diocese setting and whether a parish is free depends on the other clusters, both decided by the server.
 */

/** Column sizes of dbo.Cluster and the parish count rule of `ClusterLimits`; the API validator is authoritative. */
export const CLUSTER_FIELD_LIMITS = Object.freeze({
  code: 20,
  name: 250,
  minParishes: 2,
  maxParishes: 50,
} as const)

/** The texts of the form rules: Title Case sentences that name the field, as the server words them. */
export const CLUSTER_MESSAGES = Object.freeze({
  codeTooLong: 'Cluster Id Is Too Long.',
  nameRequired: 'Cluster Name Is Required.',
  nameTooLong: 'Cluster Name Is Too Long.',
  parishesTooFew: 'Select At Least Two Parishes For The Cluster.',
  parishesTooMany: 'A Cluster Can Hold At Most 50 Parishes.',
  mainParishRequired: 'Main Parish Is Required.',
  mainParishNotInCluster: 'The Main Parish Must Be One Of The Selected Parishes.',
} as const)

/** The schema of the cluster form (`toInput` of the module turns it into the API body). */
export const clusterSchema = z
  .object({
    code: z.string().trim().max(CLUSTER_FIELD_LIMITS.code, CLUSTER_MESSAGES.codeTooLong),
    name: z.string().trim().min(1, CLUSTER_MESSAGES.nameRequired).max(CLUSTER_FIELD_LIMITS.name, CLUSTER_MESSAGES.nameTooLong),
    parishIds: z.array(z.string()).min(CLUSTER_FIELD_LIMITS.minParishes, CLUSTER_MESSAGES.parishesTooFew).max(CLUSTER_FIELD_LIMITS.maxParishes, CLUSTER_MESSAGES.parishesTooMany),
    mainParishId: z.string().min(1, CLUSTER_MESSAGES.mainParishRequired),
    pastorId: z.string(),
    notes: z.string(),
  })
  .refine((v) => v.mainParishId === '' || v.parishIds.includes(v.mainParishId), { path: ['mainParishId'], message: CLUSTER_MESSAGES.mainParishNotInCluster })
