import type { TableState } from '@app/components/dataTable'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { ConnectCard, ConnectCardFormValues, ConnectCardInput, ConnectCardLookup, ConnectCardQuery } from '../types/ConnectCard.types'
import { CONNECT_CARD_TYPE } from '../validators/ConnectCard.validator'

/** The id the edit and view screens received in `location.state` (`{ id }`), or `undefined`. */
export const connectCardIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The word in the name of a card that invites people to volunteer (a card has no type for it: the parish types its name). */
const VOLUNTEER_CARD_NAME = /volunteer/i

/** True for a card that invites people to volunteer: the card then links to the ministries, where "I'm Interested" tells the leader. */
export const isVolunteerCard = (card: Pick<ConnectCard, 'name'>): boolean => VOLUNTEER_CARD_NAME.test(card.name)

/** The query of the grid: the table state and the type filter (an id text, `''` for every type). */
export const toConnectCardQuery = (typeId: string, state: TableState): ConnectCardQuery => ({
  typeId: toPositiveInt(typeId),
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The options of a lookup select. */
export const lookupOptions = (items: ConnectCardLookup[]) => items.map((item) => ({ value: idToText(item.id), label: item.name }))

/** Which fields a type uses. */
export const fieldsOfType = (typeId: string) => ({
  link: typeId === CONNECT_CARD_TYPE.link,
  content: typeId === CONNECT_CARD_TYPE.page || typeId === CONNECT_CARD_TYPE.quote,
  footer: typeId === CONNECT_CARD_TYPE.quote,
  background: typeId !== '',
  gallery: typeId === CONNECT_CARD_TYPE.gallery,
})

/** A new form. */
export const emptyConnectCard = (): ConnectCardFormValues => ({
  typeId: '', name: '', roleIds: [], dateFrom: '', dateTo: '', link: '', content: '', footer: '', background: [], removeBackground: false,
})

/** Fills the edit form from the API row. */
export const toConnectCardFormValues = (card: ConnectCard): ConnectCardFormValues => ({
  typeId: idToText(card.typeId),
  name: card.name,
  roleIds: card.audiences.map((role) => idToText(role.id)),
  dateFrom: isoDatePart(card.dateFrom),
  dateTo: isoDatePart(card.dateTo),
  link: card.link ?? '',
  content: card.content ?? '',
  footer: card.footer ?? '',
  background: [],
  removeBackground: false,
})

/** The multipart fields of a save: only the fields of the type are sent. */
export const toConnectCardInput = (id: number | undefined, v: ConnectCardFormValues): ConnectCardInput => {
  const used = fieldsOfType(v.typeId)
  return {
    id,
    typeId: id === undefined ? toPositiveInt(v.typeId) : undefined,
    name: v.name.trim(),
    dateFrom: v.dateFrom,
    dateTo: v.dateTo,
    link: used.link ? emptyToUndefined(v.link) : undefined,
    content: used.content ? emptyToUndefined(v.content) : undefined,
    footer: used.footer ? emptyToUndefined(v.footer) : undefined,
    roleIds: v.roleIds.map((role) => toPositiveInt(role)).filter((role): role is number => role !== undefined),
    background: v.background[0],
    removeBackground: id !== undefined && v.removeBackground && v.background.length === 0 ? true : undefined,
  }
}