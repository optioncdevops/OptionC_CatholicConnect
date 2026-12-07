import { z } from 'zod'
import { toSentenceCase } from '@app/utilities/valueConvert'
import type { SupportDataNodeId } from '../types/DataAcquisition.types'
import { CIRCULAR_CATEGORY_NODE_ID, CIRCULAR_ISSUER_NODE_ID, EVENT_CATEGORY_NODE_ID, NEWSLETTER_PUBLICATION_NODE_ID, NEWS_CATEGORY_NODE_ID } from '../utils/dataAcquisitionUtils'

/**
 * The column sizes the API validator allows (`DioceseLimits`): a role name 50 (`dbo.Role.RoleName`), a news category name 100 (`dbo.NewsCategory.Name`), an event
 * category name 100 (`dbo.ChurchEventCategory.Name`), a newsletter publication name 100 (`dbo.NewsletterPublication.Name`), a circular issuer name 100
 * (`dbo.CircularIssuer.Name`), a circular category name 100 (`dbo.CircularCategory.Name`).
 */
export const SUPPORT_DATA_FIELD_LIMITS = Object.freeze({
  roleName: 50, newsCategoryName: 100, eventCategoryName: 100, newsletterPublicationName: 100, circularIssuerName: 100, circularCategoryName: 100,
} as const)

/** The texts of the form rules: they name the field (the label of the list, "User Role Is Required."); the API validator (`SupportDataValidators`) stays authoritative and answers its own text. */
export const SUPPORT_DATA_MESSAGES = Object.freeze({
  nameRequired: (label: string) => `${toSentenceCase(label)} is required.`,
  nameTooLong: (label: string) => `${toSentenceCase(label)} is too long.`,
})

/** The most characters the name of a row of the node may have: 100 for a news or an event category, a newsletter publication and a circular issuer or category, 50 for a user role. */
export const supportDataNameLimit = (nodeId: SupportDataNodeId): number => {
  if (nodeId === NEWS_CATEGORY_NODE_ID) return SUPPORT_DATA_FIELD_LIMITS.newsCategoryName
  if (nodeId === EVENT_CATEGORY_NODE_ID) return SUPPORT_DATA_FIELD_LIMITS.eventCategoryName
  if (nodeId === NEWSLETTER_PUBLICATION_NODE_ID) return SUPPORT_DATA_FIELD_LIMITS.newsletterPublicationName
  if (nodeId === CIRCULAR_ISSUER_NODE_ID) return SUPPORT_DATA_FIELD_LIMITS.circularIssuerName
  if (nodeId === CIRCULAR_CATEGORY_NODE_ID) return SUPPORT_DATA_FIELD_LIMITS.circularCategoryName
  return SUPPORT_DATA_FIELD_LIMITS.roleName
}

/**
 * Form rules of the add and edit dialog (User Role, News Category, Event Category, Newsletter Publication, Circular Issuer and Circular Category, the editable lists): a preview of the API validator that shows the same texts. The
 * server stays authoritative: it also refuses a duplicate name, a global role or system category and a row of another diocese.
 */
export const supportDataSchema = (nodeId: SupportDataNodeId, label: string) => z.object({
  name: z.string().trim().min(1, SUPPORT_DATA_MESSAGES.nameRequired(label)).max(supportDataNameLimit(nodeId), SUPPORT_DATA_MESSAGES.nameTooLong(label)),
})
