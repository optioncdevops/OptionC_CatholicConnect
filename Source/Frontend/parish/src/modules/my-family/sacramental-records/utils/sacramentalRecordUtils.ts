import type { BadgeTone } from '@app/components/ui'
import { joinFilled } from '@app/utilities/valueConvert'
import type { SacramentStatus, SacramentalRecord, SacramentalRecordKind, SacramentalRecordMember } from '../types/SacramentalRecord.types'

/** What the page shows of one register: its name, the labels of the date and the minister, and whether a certificate can be requested for it. */
interface SacramentKindInfo {
  name: string
  dateLabel: string
  ministerLabel: string
  /** A certificate of this register can be asked for on Certificate Requests (Baptism, First Holy Communion, Confirmation, Matrimony). */
  hasCertificate: boolean
  /** What the empty card says when nothing is recorded. */
  emptyText: string
}

/** The registers, by kind, in the order of a life. */
const KINDS: Readonly<Record<SacramentalRecordKind, SacramentKindInfo>> = Object.freeze({
  1: { name: 'Baptism', dateLabel: 'Date Of Baptism', ministerLabel: 'Minister', hasCertificate: true, emptyText: 'Baptisms are recorded by the parish that baptized; ask the parish office to add an entry from another parish.' },
  2: { name: 'First Holy Communion', dateLabel: 'Date', ministerLabel: 'Celebrant', hasCertificate: true, emptyText: 'First Holy Communion is recorded by the parish where it was celebrated.' },
  3: { name: 'Confirmation', dateLabel: 'Date', ministerLabel: 'Minister', hasCertificate: true, emptyText: 'Confirmation is recorded by the parish where it was celebrated.' },
  4: { name: 'Holy Matrimony', dateLabel: 'Date Of Marriage', ministerLabel: 'Officiant', hasCertificate: true, emptyText: 'Marriages are recorded by the parish where the wedding took place.' },
  6: { name: 'Anointing Of The Sick', dateLabel: 'Date', ministerLabel: 'Priest', hasCertificate: false, emptyText: 'For a priest to visit someone who is ill or before surgery, contact the parish office.' },
  5: { name: 'Funeral', dateLabel: 'Date Of Burial', ministerLabel: 'Minister', hasCertificate: false, emptyText: 'No funeral is recorded.' },
})

/** The registers the page always shows, in the order of a life; a funeral card is added only when one is recorded. */
const ALWAYS_SHOWN: readonly SacramentalRecordKind[] = [1, 2, 3, 4, 6]

/** The name of a register. */
export const sacramentName = (kind: SacramentalRecordKind): string => KINDS[kind].name

/** The label of the date of a register's entry ("Date Of Baptism"). */
export const sacramentDateLabel = (kind: SacramentalRecordKind): string => KINDS[kind].dateLabel

/** The label of the minister of a register's entry ("Celebrant"). */
export const sacramentMinisterLabel = (kind: SacramentalRecordKind): string => KINDS[kind].ministerLabel

/** True when a certificate of the register can be asked for on Certificate Requests. */
export const sacramentHasCertificate = (kind: SacramentalRecordKind): boolean => KINDS[kind].hasCertificate

/** The text of the card of a register with nothing recorded. */
export const sacramentEmptyText = (kind: SacramentalRecordKind): string => KINDS[kind].emptyText

/** The registers to show for a member: the five of a life, and Funeral when an entry exists. */
export const shownSacramentKinds = (records: readonly SacramentalRecord[]): SacramentalRecordKind[] =>
  records.some((record) => record.kind === 5) ? [...ALWAYS_SHOWN, 5] : [...ALWAYS_SHOWN]

/** The id of a register's card (the timeline scrolls to it). */
export const sacramentCardId = (kind: SacramentalRecordKind): string => `sectionSacrament${String(kind)}`

/** The register reference of an entry ("Book 3, Page 12, Entry 45"), or '' when the register has none. */
export const registerReference = (record: SacramentalRecord): string =>
  joinFilled([record.bookNumber ? `Book ${record.bookNumber}` : null, record.bookPage ? `Page ${record.bookPage}` : null, record.entryNumber ? `Entry ${record.entryNumber}` : null])

/** The entries of one register, oldest first. */
export const recordsOfKind = (records: readonly SacramentalRecord[], kind: SacramentalRecordKind): SacramentalRecord[] =>
  records.filter((record) => record.kind === kind).sort((a, b) => a.sacramentDate.localeCompare(b.sacramentDate))

/** Whether the member's sacrament summary says the sacrament is received (Baptism, First Holy Communion, Confirmation, Matrimony), even without a register entry here. */
const receivedInSummary = (status: SacramentStatus | undefined, kind: SacramentalRecordKind): boolean =>
  status !== undefined && (kind === 1 ? status.hasBaptism : kind === 2 ? status.hasEucharist : kind === 3 ? status.hasConfirmation : kind === 4 ? status.hasMatrimony : false)

/** Received: a register entry, or a date in the member's sacrament summary. */
export const isSacramentReceived = (records: readonly SacramentalRecord[], status: SacramentStatus | undefined, kind: SacramentalRecordKind): boolean =>
  records.some((record) => record.kind === kind) || receivedInSummary(status, kind)

/** The tone of a register's status chip: green when received, grey when nothing is recorded. */
export const sacramentStatusTone = (received: boolean): BadgeTone => (received ? 'success' : 'neutral')

/** The text of a register's status chip. */
export const sacramentStatusLabel = (received: boolean): string => (received ? 'Received' : 'No Record')

/** The entries newest first, for the Record History card. */
export const recordHistory = (records: readonly SacramentalRecord[]): SacramentalRecord[] =>
  [...records].sort((a, b) => b.sacramentDate.localeCompare(a.sacramentDate) || b.kind - a.kind)

/** The member shown first: the signed-in member, else the first one the API lists. */
export const defaultMemberId = (members: readonly SacramentalRecordMember[]): number | undefined =>
  (members.find((member) => member.isSelf) ?? members[0])?.id

/** The key of a member's button in the member strip (the strip keys are text). */
export const memberKey = (memberId: number | undefined): string => (memberId === undefined ? '' : String(memberId))

/** A stable id of an entry: the register and the entry, with the member (a marriage of two family members appears once per spouse). */
export const sacramentalRecordRowId = (record: SacramentalRecord): string => `${String(record.kind)}-${String(record.entryId)}-${String(record.memberId)}`
