import { z } from 'zod'
import { hasRichText } from '@app/utilities/hasRichText'

/** The column sizes of Parish.ConnectCard (script 094) and the rules of `ConnectCardDTOValidator`; the API is authoritative. */
export const CONNECT_CARD_FIELD_LIMITS = Object.freeze({ name: 150, link: 250, footer: 50, content: 20000, rolesMax: 20 } as const)

/** The image rules of the API (P58): JPEG or PNG of at most 2 MB, at most 10 gallery images. */
export const CONNECT_CARD_FILE_LIMITS = Object.freeze({ maxSizeMb: 2, extensions: ['jpg', 'jpeg', 'png'], maxImages: 10, maxNameLength: 255 } as const)

/** The card types (the legacy ids). */
export const CONNECT_CARD_TYPE = Object.freeze({ page: '1', link: '2', quote: '6', gallery: '8' } as const)

/** The texts of the form rules (the same as the API validator). */
export const CONNECT_CARD_MESSAGES = Object.freeze({
  typeRequired: 'Card Type Is Required.',
  nameRequired: 'Card Name Is Required.',
  nameTooLong: 'Card Name Must Be 150 Characters Or Fewer.',
  showToRequired: 'Show To Is Required.',
  showToTooMany: 'At Most 20 Roles Can Be Chosen.',
  dateFromRequired: 'Date From Is Required.',
  dateToRequired: 'Date To Is Required.',
  dateToBeforeFrom: 'Date To Must Be On Or After Date From.',
  linkRequired: 'Link Is Required.',
  linkInvalid: 'Please Enter A Valid URL (http://www.example.com/index.html).',
  linkTooLong: 'Link Must Be 250 Characters Or Fewer.',
  contentRequired: 'Content Is Required.',
  contentTooLong: 'Content Must Be 20000 Characters Or Fewer.',
  footerTooLong: 'Footer Must Be 50 Characters Or Fewer.',
  fileNameTooLong: 'File Name Must Be 255 Characters Or Fewer.',
  tooManyImages: 'A Gallery Card Holds At Most 10 Images.',
  backgroundRequired: 'Background Image Is Required.',
} as const)

/** An absolute http or https address (the API checks the same with `Uri`). */
const WEB_ADDRESS = /^https?:\/\/[^\s/$.?#].[^\s]*$/i

/**
 * The schema of the form: the fields each type uses (a link for a Link Card, content for a Page or Quote Card, a footer for a Quote Card, a background for every
 * type but the Quote Card; `hasBackground` is the stored background of an edited card). The server checks the same rules and the roles.
 */
export const connectCardSchema = (hasBackground: boolean) =>
  z
    .object({
      typeId: z.string().min(1, CONNECT_CARD_MESSAGES.typeRequired),
      name: z.string().trim().min(1, CONNECT_CARD_MESSAGES.nameRequired).max(CONNECT_CARD_FIELD_LIMITS.name, CONNECT_CARD_MESSAGES.nameTooLong),
      roleIds: z.array(z.string()).min(1, CONNECT_CARD_MESSAGES.showToRequired).max(CONNECT_CARD_FIELD_LIMITS.rolesMax, CONNECT_CARD_MESSAGES.showToTooMany),
      dateFrom: z.string().min(1, CONNECT_CARD_MESSAGES.dateFromRequired),
      dateTo: z.string().min(1, CONNECT_CARD_MESSAGES.dateToRequired),
      link: z.string().trim().max(CONNECT_CARD_FIELD_LIMITS.link, CONNECT_CARD_MESSAGES.linkTooLong),
      content: z.string().trim().max(CONNECT_CARD_FIELD_LIMITS.content, CONNECT_CARD_MESSAGES.contentTooLong),
      footer: z.string().trim().max(CONNECT_CARD_FIELD_LIMITS.footer, CONNECT_CARD_MESSAGES.footerTooLong),
      background: z.array(z.instanceof(File)).refine((files) => files.every((file) => file.name.length <= CONNECT_CARD_FILE_LIMITS.maxNameLength), CONNECT_CARD_MESSAGES.fileNameTooLong),
      removeBackground: z.boolean(),
    })
    .superRefine((v, ctx) => {
      if (v.dateFrom !== '' && v.dateTo !== '' && v.dateTo < v.dateFrom) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: CONNECT_CARD_MESSAGES.dateToBeforeFrom })
      if (v.typeId === CONNECT_CARD_TYPE.link && v.link === '') ctx.addIssue({ code: 'custom', path: ['link'], message: CONNECT_CARD_MESSAGES.linkRequired })
      if (v.typeId === CONNECT_CARD_TYPE.link && v.link !== '' && !WEB_ADDRESS.test(v.link)) ctx.addIssue({ code: 'custom', path: ['link'], message: CONNECT_CARD_MESSAGES.linkInvalid })
      if ((v.typeId === CONNECT_CARD_TYPE.page || v.typeId === CONNECT_CARD_TYPE.quote) && !hasRichText(v.content)) ctx.addIssue({ code: 'custom', path: ['content'], message: CONNECT_CARD_MESSAGES.contentRequired })
      if (v.typeId !== '' && v.typeId !== CONNECT_CARD_TYPE.quote && v.background.length === 0 && !hasBackground) ctx.addIssue({ code: 'custom', path: ['background'], message: CONNECT_CARD_MESSAGES.backgroundRequired })
    })