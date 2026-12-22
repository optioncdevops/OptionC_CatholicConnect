import { z } from 'zod'
import { containsHtmlTag, isCodeText } from '@app/utilities/textRules'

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
  /** The most text characters of the notes editor (tags not counted). The column holds more, so this is a limit of the form only (as the diocese profile's notes). */
  notes: 500,
} as const)

/** The texts of the form rules: sentence-case sentences that name the field. */
export const CLUSTER_MESSAGES = Object.freeze({
  codeRequired: 'Cluster id is required.',
  codeTooLong: 'Cluster id is too long.',
  codeInvalid: 'Cluster id must start with a letter or digit and contain only letters, digits, periods, underscores and hyphens.',
  nameRequired: 'Cluster name is required.',
  nameTooLong: 'Cluster name is too long.',
  nameHtml: 'Cluster name must not contain HTML tags.',
  parishesTooFew: 'Select at least two parishes for the cluster.',
  parishesTooMany: 'A cluster can hold at most 50 parishes.',
  mainParishRequired: 'Main parish is required.',
  pastorRequired: 'Parish priest is required.',
  mainParishNotInCluster: 'The main parish must be one of the selected parishes.',
} as const)

/** The schema of the cluster form (`toInput` of the module turns it into the API body). The Id is required when the form shows it for typing (`codeRequired`: an add on a diocese that types its ids). */
export const clusterSchema = (codeRequired: boolean) => z
  .object({
    code: codeRequired
      ? z.string().trim().min(1, CLUSTER_MESSAGES.codeRequired).max(CLUSTER_FIELD_LIMITS.code, CLUSTER_MESSAGES.codeTooLong).refine(isCodeText, CLUSTER_MESSAGES.codeInvalid)
      : z.string().trim().max(CLUSTER_FIELD_LIMITS.code, CLUSTER_MESSAGES.codeTooLong).refine(isCodeText, CLUSTER_MESSAGES.codeInvalid),
    name: z.string().trim().min(1, CLUSTER_MESSAGES.nameRequired).max(CLUSTER_FIELD_LIMITS.name, CLUSTER_MESSAGES.nameTooLong).refine((value) => !containsHtmlTag(value), CLUSTER_MESSAGES.nameHtml),
    parishIds: z.array(z.string()).min(CLUSTER_FIELD_LIMITS.minParishes, CLUSTER_MESSAGES.parishesTooFew).max(CLUSTER_FIELD_LIMITS.maxParishes, CLUSTER_MESSAGES.parishesTooMany),
    mainParishId: z.string().min(1, CLUSTER_MESSAGES.mainParishRequired),
    pastorId: z.string().min(1, CLUSTER_MESSAGES.pastorRequired),
    notes: z.string(),
  })
  .refine((v) => v.mainParishId === '' || v.parishIds.includes(v.mainParishId), { path: ['mainParishId'], message: CLUSTER_MESSAGES.mainParishNotInCluster })
