import type { DirectoryKind } from '../types/CatholicSchool.types'

/** Student Search limits: the legacy page asks for 2 to 50 characters; the legacy procedure ignores a shorter text. */
export const STUDENT_SEARCH_LIMITS = Object.freeze({ minLength: 2, maxLength: 50 } as const)

/** The characters the legacy search would read as SQL wildcards (`%` any text, `_` any character): with them a two-character search lists every student of the diocese. */
const LEGACY_WILDCARDS = /[%_[\]]/

/** Student Search messages (Title Case, rule F-17). */
export const STUDENT_SEARCH_MESSAGES = Object.freeze({
  tooShort: 'Please Enter 2 Or More Characters.',
  wildcard: 'Search Cannot Contain %, _, [ Or ].',
} as const)

/** The search text as typed, or the message that refuses it (too short after trimming, or holding a legacy wildcard). */
export const validateStudentSearch = (text: string): string | undefined => {
  const trimmed = text.trim()
  if (trimmed.length < STUDENT_SEARCH_LIMITS.minLength) return STUDENT_SEARCH_MESSAGES.tooShort
  if (LEGACY_WILDCARDS.test(trimmed)) return STUDENT_SEARCH_MESSAGES.wildcard
  return undefined
}

/** The directory kinds the legacy `CatholicSchoolDirectory/GetContacts` accepts, with their tab labels (legacy order: Staff, Parents, Students, Alumni). */
export const DIRECTORY_KINDS: readonly { kind: DirectoryKind; label: string }[] = Object.freeze([
  { kind: 'school-staff', label: 'Staff' },
  { kind: 'parents', label: 'Parents' },
  { kind: 'students', label: 'Students' },
  { kind: 'school-alumni', label: 'Alumni' },
])

/** Whether a text is one of the directory kinds. */
export const isDirectoryKind = (value: string): value is DirectoryKind => DIRECTORY_KINDS.some((item) => item.kind === value)
