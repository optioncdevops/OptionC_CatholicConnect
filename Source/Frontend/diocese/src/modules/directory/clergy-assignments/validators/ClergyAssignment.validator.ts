import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import type { PostTabKey, TransferMove } from '../types/ClergyAssignment.types'

/*
 * Rules of the Clergy Assignments screens: a preview of what the API will check. The API validator is authoritative.
 */

/** Limits of a transfer; the API validator is authoritative. */
export const CLERGY_TRANSFER_LIMITS = Object.freeze({ maxMoves: 200 } as const)

/** Limits of the text fields of an assignment; the API validator is authoritative. */
export const CLERGY_FIELD_LIMITS = Object.freeze({ person: 100, home: 150, city: 100, country: 100, notes: 500 } as const)

/** The texts of the rules: Title Case sentences that name the field. */
export const CLERGY_MESSAGES = Object.freeze({
  noneSelected: 'Select At Least One Priest To Transfer.',
  tooMany: 'A Transfer Can Hold At Most 200 Priests.',
  roleRequired: 'Role Is Required For Every Priest Who Is Transferred.',
  parishPriestConflict: 'Only One Parish Priest Can Be Assigned To A Parish.',
  priestRequired: 'Priest Is Required.',
  personRequired: 'Priest Name Is Required.',
  personTooLong: 'Priest Name Must Be At Most 100 Characters.',
  homeRequired: 'Home Diocese Or Order Is Required.',
  homeTooLong: 'Home Diocese Or Order Must Be At Most 150 Characters.',
  placeRequired: 'This Field Is Required.',
  cityTooLong: 'City Must Be At Most 100 Characters.',
  countryTooLong: 'Country Must Be At Most 100 Characters.',
  notesTooLong: 'Notes Must Be At Most 500 Characters.',
  startRequired: 'Start Date Is Required.',
  startInFuture: 'Start Date Cannot Be In The Future.',
  untilRequired: 'This Date Is Required.',
  untilBeforeStart: 'This Date Must Be After The Start Date.',
  standingRequired: 'Letter Of Good Standing Date Is Required.',
} as const)

/** The role that only one person can hold in a parish. */
export const PARISH_PRIEST_ROLE = 'Parish Priest'

/** The first problem of a transfer, or `undefined` when it may be sent: at least one move, at most 200, a role on each, and one parish priest per parish. */
export const validateClergyTransfer = (moves: readonly TransferMove[], parishOf: (move: TransferMove) => string): string | undefined => {
  if (moves.length === 0) return CLERGY_MESSAGES.noneSelected
  if (moves.length > CLERGY_TRANSFER_LIMITS.maxMoves) return CLERGY_MESSAGES.tooMany
  if (moves.some((move) => move.roleName.trim() === '')) return CLERGY_MESSAGES.roleRequired
  const priestParishes = moves.filter((move) => move.roleName === PARISH_PRIEST_ROLE).map(parishOf)
  return new Set(priestParishes).size === priestParishes.length ? undefined : CLERGY_MESSAGES.parishPriestConflict
}

/**
 * The schema of the add or edit form of an assignment of the given tab. The place, role and start date are always required; a diocesan priest is picked when the
 * assignment is added; the outside clergy need the name, home diocese or order, end date and letter of good standing; the study tab needs the expected return.
 * A required field that is empty shows only its "Is Required" message.
 */
export const postAssignmentSchema = (type: PostTabKey, isEdit: boolean) =>
  z.object({
    userId: z.string(),
    person: z.string().trim().max(CLERGY_FIELD_LIMITS.person, CLERGY_MESSAGES.personTooLong),
    home: z.string().trim().max(CLERGY_FIELD_LIMITS.home, CLERGY_MESSAGES.homeTooLong),
    place: z.string().min(1, CLERGY_MESSAGES.placeRequired),
    role: z.string().min(1, CLERGY_MESSAGES.placeRequired),
    city: z.string().trim().max(CLERGY_FIELD_LIMITS.city, CLERGY_MESSAGES.cityTooLong),
    country: z.string().trim().max(CLERGY_FIELD_LIMITS.country, CLERGY_MESSAGES.countryTooLong),
    start: z.string().min(1, CLERGY_MESSAGES.startRequired).refine((value) => !isFutureIsoDate(value), CLERGY_MESSAGES.startInFuture),
    expectedEnd: z.string(),
    goodStandingOn: z.string(),
    keepsPost: z.boolean(),
    notes: z.string().trim().max(CLERGY_FIELD_LIMITS.notes, CLERGY_MESSAGES.notesTooLong),
  }).superRefine((values, context) => {
    const need = (path: keyof typeof values, message: string) => {
      context.addIssue({ code: 'custom', path: [path], message })
    }
    if (type === 'outside') {
      if (values.person === '') need('person', CLERGY_MESSAGES.personRequired)
      if (values.home === '') need('home', CLERGY_MESSAGES.homeRequired)
      if (values.goodStandingOn === '') need('goodStandingOn', CLERGY_MESSAGES.standingRequired)
    } else if (!isEdit && values.userId === '') need('userId', CLERGY_MESSAGES.priestRequired)
    if ((type === 'study' || type === 'outside') && values.expectedEnd === '') need('expectedEnd', CLERGY_MESSAGES.untilRequired)
    if (values.expectedEnd !== '' && values.start !== '' && values.expectedEnd <= values.start) need('expectedEnd', CLERGY_MESSAGES.untilBeforeStart)
  })
