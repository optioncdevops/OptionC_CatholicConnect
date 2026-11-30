import { z } from 'zod'

/** Column size of the category name (the API's category validator, phase 2 API contract); the API validator is authoritative. */
export const CATEGORY_FIELD_LIMITS = Object.freeze({ categoryName: 100 } as const)

/** The texts of the form: the API's own texts, Title Case sentences that name the field. */
export const CATEGORY_MESSAGES = Object.freeze({
  categoryNameRequired: 'Category Name Is Required.',
  categoryNameTooLong: `Category Name Must Be At Most ${String(CATEGORY_FIELD_LIMITS.categoryName)} Characters.`,
} as const)

/** The schema of the category dialog: the name is required and at most 100 characters; spaces, digits and symbols are allowed. */
export const categorySchema = z.object({
  categoryName: z.string().trim().min(1, CATEGORY_MESSAGES.categoryNameRequired).max(CATEGORY_FIELD_LIMITS.categoryName, CATEGORY_MESSAGES.categoryNameTooLong),
})
