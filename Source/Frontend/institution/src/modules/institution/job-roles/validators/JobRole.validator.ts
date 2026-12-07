import { z } from 'zod'

/** The column size and range of Institution.JobRole (`JobRoleLimits`, `JobRoleBaseDTOValidator` of the Institution API); the API validator is authoritative. */
export const JOB_ROLE_FIELD_LIMITS = Object.freeze({ name: 100, displayOrderDigits: 4 } as const)

/** The texts of the form rules (the same as `JobRoleMessages` of the API). */
export const JOB_ROLE_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Must Be At Most 100 Characters.',
  categoryRequired: 'Category Is Required.',
  displayOrderInvalid: 'Display Order Must Be Between 0 And 9999.',
} as const)

/** A display order: a whole number of one to four digits (0 to 9999). */
const DISPLAY_ORDER_PATTERN = /^\d{1,4}$/

/** The schema of the job role dialog: a preview of the API validator with the same texts. Whether the name is free is checked by the server. */
export const jobRoleSchema = z.object({
  name: z.string().trim().min(1, JOB_ROLE_MESSAGES.nameRequired).max(JOB_ROLE_FIELD_LIMITS.name, JOB_ROLE_MESSAGES.nameTooLong),
  roleCategoryId: z.string().min(1, JOB_ROLE_MESSAGES.categoryRequired),
  displayOrder: z.string().trim().regex(DISPLAY_ORDER_PATTERN, JOB_ROLE_MESSAGES.displayOrderInvalid),
  isActive: z.boolean(),
})
