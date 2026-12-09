import { idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { SacramentalRecord, SacramentalRecordKind, SacramentalRecordMember, SacramentalRecordQuery } from '../types/SacramentalRecord.types'

/** The names of the registers, by kind. */
const KIND_NAMES: Readonly<Record<SacramentalRecordKind, string>> = Object.freeze({
  1: 'Baptism',
  2: 'Holy Eucharist',
  3: 'Confirmation',
  4: 'Holy Matrimony',
  5: 'Funeral',
  6: 'Anointing Of The Sick',
})

/** The name of the register of an entry. */
export const sacramentName = (kind: SacramentalRecordKind): string => KIND_NAMES[kind]

/** The register reference of an entry ("Book 3, Page 12, Entry 45"), or '' when the register has none. */
export const registerReference = (record: SacramentalRecord): string =>
  joinFilled([record.bookNumber ? `Book ${record.bookNumber}` : null, record.bookPage ? `Page ${record.bookPage}` : null, record.entryNumber ? `Entry ${record.entryNumber}` : null])

/** The options of the Family Member filter: the member names with their relationship. */
export const memberFilterOptions = (members: readonly SacramentalRecordMember[]): { value: string; label: string }[] =>
  members.map((member) => ({ value: idToText(member.id), label: `${member.fullName} (${member.relationshipName})` }))

/** The query of the records from the filter text: '' is every viewable member. */
export const toSacramentalRecordQuery = (memberFilter: string): SacramentalRecordQuery => ({ memberId: toPositiveInt(memberFilter) })

/** A stable row id: the register and the entry, with the member (a marriage of two family members appears once per spouse). */
export const sacramentalRecordRowId = (record: SacramentalRecord): string => `${String(record.kind)}-${String(record.entryId)}-${String(record.memberId)}`
