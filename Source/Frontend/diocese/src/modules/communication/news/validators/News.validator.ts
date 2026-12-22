import { z } from 'zod'
import { richTextLength, hasMarkup } from '@app/utilities/richText'
import { megabytesToBytes } from '@app/utilities/fileSize'
import type { NewsFile } from '../types/News.types'

/** The column sizes of dbo.News and dbo.NewsTag (script 158) and the rules of the News validators (DPCommon); the API is authoritative. */
export const NEWS_FIELD_LIMITS = Object.freeze({ title: 200, author: 150, shortDescription: 500, description: 100000, descriptionText: 1000, url: 500, tag: 50, tagsMax: 10 } as const)

/** The file rules of the API: the banner and the gallery JPEG or PNG and the attachments PDF, each at most 1 MB on this form (the API allows 5 MB and 10 MB), at most 20 gallery images and 10 attachments. */
export const NEWS_FILE_LIMITS = Object.freeze({
  image: { maxSizeMb: 1, extensions: ['jpg', 'jpeg', 'png'], maxCount: 20 },
  attachment: { maxSizeMb: 1, extensions: ['pdf'], maxCount: 10 },
} as const)

/** The news types (`NewsType`): 1 Vatican, 2 Diocese, 3 Parish. */
export const NEWS_TYPE = Object.freeze({ vatican: '1', diocese: '2', parish: '3' } as const)

/** The statuses (`Status`): 1 Draft, 2 Published, 3 Archived. */
export const NEWS_STATUS = Object.freeze({ draft: '1', published: '2', archived: '3' } as const)

/** The kinds of a news file (`Kind`): 1 a gallery image, 2 an attachment. */
export const NEWS_FILE_KIND = Object.freeze({ image: 1, attachment: 2 } as const)

/** The types a Diocese portal user may choose on the form (the API refuses Parish, code -2). */
export const NEWS_FORM_TYPE_OPTIONS = Object.freeze([{ value: NEWS_TYPE.vatican, label: 'Vatican' }, { value: NEWS_TYPE.diocese, label: 'Diocese' }] as const)

/** The types of the Type filter (the Diocese portal lists diocese items only, so never Parish). */
export const NEWS_TYPE_OPTIONS = NEWS_FORM_TYPE_OPTIONS

/** The statuses of the form and the Status filter. */
export const NEWS_STATUS_OPTIONS = Object.freeze([{ value: NEWS_STATUS.draft, label: 'Draft' }, { value: NEWS_STATUS.published, label: 'Published' }, { value: NEWS_STATUS.archived, label: 'Archived' }] as const)

/** The texts of the form and file rules, copied exactly from the server (`DPCommonMessageCatalog`, the News messages). */
export const NEWS_MESSAGES = Object.freeze({
  expiresAtInPast: 'Expires At Cannot Be In The Past.',
  titleHasMarkup: 'Title Cannot Contain HTML Tags.',
  categoryRequired: 'Category Is Required.',
  typeInvalid: 'Type Is Not Valid.',
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Must Be 200 Characters Or Fewer.',
  newsDateInvalid: 'News Date Is Required And Must Be A Valid Date.',
  newsTimeInvalid: 'News Time Must Be A Valid Time.',
  authorTooLong: 'Author Must Be 150 Characters Or Fewer.',
  shortDescriptionRequired: 'Short Description Is Required.',
  shortDescriptionTooLong: 'Short Description Must Be 500 Characters Or Fewer.',
  descriptionTooLong: 'Description Must Be 100,000 Characters Or Fewer.',
  descriptionTextTooLong: 'Description Must Be 1,000 Characters Or Fewer.',
  videoUrlInvalid: 'Video URL Must Be A Valid Http Or Https Link Of At Most 500 Characters.',
  sourceUrlInvalid: 'Source URL Must Be A Valid Http Or Https Link Of At Most 500 Characters.',
  tooManyTags: 'A News Item Holds At Most 10 Tags.',
  tagInvalid: 'Each Tag Must Be 1 To 50 Characters.',
  tagDuplicate: 'Each Tag Can Be Added Only Once.',
  statusInvalid: 'Status Is Not Valid.',
  publishAtRequired: 'Publish At Is Required.',
  expiresAtBeforePublishAt: 'Expires At Must Be After Publish At.',
  parishesRequired: 'Select All Parishes Or At Least One Parish.',
  tooManyFiles: 'A News Item Holds At Most 20 Gallery Images And 10 Attachments.',
  imageInvalidType: 'Image Must Be A PNG Or JPEG Image.',
  imageTooLarge: 'Image Must Be 1 MB Or Smaller.',
  attachmentInvalidType: 'Attachment Must Be A PDF File.',
  attachmentTooLarge: 'Attachment Must Be 1 MB Or Smaller.',
} as const)

/** An absolute http or https address (the API checks the same with `Uri`). */
const WEB_ADDRESS = /^https?:\/\/[^\s/$.?#].[^\s]*$/i

/** A `HH:mm` time (the API reads the same form). */
const TIME = /^([01]\d|2[0-3]):[0-5]\d$/

/** An optional link: empty, or an absolute http or https address of at most 500 characters (one server message for both rules). */
const webAddress = (invalid: string) =>
  z.string().trim().refine((value) => value === '' || (value.length <= NEWS_FIELD_LIMITS.url && WEB_ADDRESS.test(value)), invalid)

/** The support list a category is quick-added to (`SupportData/SaveSupportData` `supportDataId`): 6 News Category. */
export const NEWS_SUPPORT_LIST = Object.freeze({ newsCategory: 6 } as const)

/** The column size of a quick-added category (`dbo.NewsCategory.Name`, the Diocese Data Acquisition limit); the API is authoritative. */
export const NEWS_CATEGORY_FIELD_LIMITS = Object.freeze({ name: 100 } as const)

/** The texts of the quick add of a category. */
export const NEWS_CATEGORY_MESSAGES = Object.freeze({
  nameRequired: 'News Category Is Required.',
  nameTooLong: 'News Category Must Be 100 Characters Or Fewer.',
} as const)

/** Add News Category (the + beside Category): the name only; the server also refuses a name the diocese already has. */
export const newsCategorySchema = z.object({
  name: z.string().trim().min(1, NEWS_CATEGORY_MESSAGES.nameRequired).max(NEWS_CATEGORY_FIELD_LIMITS.name, NEWS_CATEGORY_MESSAGES.nameTooLong),
})

/**
 * The schema of the form: a preview of the API validators with the same texts; the parishes are required when All Parishes is off (the Diocese controller's rule).
 * The server also checks the category, the type, the roles and the parishes it offers.
 */
export const newsSchema = (isNew: boolean) => z
  .object({
    categoryId: z.string().min(1, NEWS_MESSAGES.categoryRequired),
    newsType: z.string().min(1, NEWS_MESSAGES.typeInvalid),
    title: z.string().trim().min(1, NEWS_MESSAGES.titleRequired).max(NEWS_FIELD_LIMITS.title, NEWS_MESSAGES.titleTooLong).refine((value) => !hasMarkup(value), NEWS_MESSAGES.titleHasMarkup),
    newsDate: z.string().min(1, NEWS_MESSAGES.newsDateInvalid),
    newsTime: z.string().refine((value) => value === '' || TIME.test(value), NEWS_MESSAGES.newsTimeInvalid),
    author: z.string().trim().max(NEWS_FIELD_LIMITS.author, NEWS_MESSAGES.authorTooLong),
    shortDescription: z.string().trim().min(1, NEWS_MESSAGES.shortDescriptionRequired).max(NEWS_FIELD_LIMITS.shortDescription, NEWS_MESSAGES.shortDescriptionTooLong),
    description: z.string().max(NEWS_FIELD_LIMITS.description, NEWS_MESSAGES.descriptionTooLong).refine((html) => richTextLength(html) <= NEWS_FIELD_LIMITS.descriptionText, NEWS_MESSAGES.descriptionTextTooLong),
    videoUrl: webAddress(NEWS_MESSAGES.videoUrlInvalid),
    sourceUrl: webAddress(NEWS_MESSAGES.sourceUrlInvalid),
    tags: z
      .array(z.string().trim().min(1, NEWS_MESSAGES.tagInvalid).max(NEWS_FIELD_LIMITS.tag, NEWS_MESSAGES.tagInvalid))
      .max(NEWS_FIELD_LIMITS.tagsMax, NEWS_MESSAGES.tooManyTags)
      .refine((tags) => new Set(tags.map((tag) => tag.trim().toLowerCase())).size === tags.length, NEWS_MESSAGES.tagDuplicate),
    status: z.string().min(1, NEWS_MESSAGES.statusInvalid),
    newsId: z.string(),
    publishAt: z.string(),
    expiresAt: z.string(),
    isFeatured: z.boolean(),
    allParishes: z.boolean(),
    parishIds: z.array(z.string()),
    roleIds: z.array(z.string()),
  })
  .superRefine((v, ctx) => {
    // On add only, a set Expires At must lie ahead (the server skips it when Expires At is not after Publish At, which the rule below reports).
    if (isNew && v.expiresAt !== '' && !(v.publishAt !== '' && v.expiresAt <= v.publishAt) && new Date(v.expiresAt).getTime() <= Date.now()) ctx.addIssue({ code: 'custom', path: ['expiresAt'], message: NEWS_MESSAGES.expiresAtInPast })
    // A draft needs no Publish At; a published or archived item does.
    if (v.status !== NEWS_STATUS.draft && v.publishAt === '') ctx.addIssue({ code: 'custom', path: ['publishAt'], message: NEWS_MESSAGES.publishAtRequired })
    if (v.publishAt !== '' && v.expiresAt !== '' && v.expiresAt <= v.publishAt) ctx.addIssue({ code: 'custom', path: ['expiresAt'], message: NEWS_MESSAGES.expiresAtBeforePublishAt })
    if (!v.allParishes && v.parishIds.length === 0) ctx.addIssue({ code: 'custom', path: ['parishIds'], message: NEWS_MESSAGES.parishesRequired })
  })

/** The outcome of `validateNewsFiles`: the files that may be sent, and the first problem found (`undefined` when every chosen file was accepted). */
export interface NewsFilesCheck {
  accepted: File[]
  message: string | undefined
}

/** The extension of a file name in lower case (`photo.JPG` gives `jpg`). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/**
 * The files of a kind (`NEWS_FILE_KIND`) that may be added to an item that already holds `existing`: a gallery image JPEG or PNG of at most 1 MB, an attachment a
 * PDF of at most 1 MB, and no more than the room left (20 gallery images, 10 attachments). A file of the wrong type or size is left out; past the room the rest
 * is left out. The server checks the bytes and the count again.
 */
export const validateNewsFiles = (existing: NewsFile[], next: File[], kind: number): NewsFilesCheck => {
  const isImage = kind === NEWS_FILE_KIND.image
  const rules = isImage ? NEWS_FILE_LIMITS.image : NEWS_FILE_LIMITS.attachment
  const room = Math.max(rules.maxCount - existing.filter((file) => file.kind === kind).length, 0)
  const valid: File[] = []
  let message: string | undefined
  for (const file of next) {
    if (!(rules.extensions as readonly string[]).includes(extensionOf(file.name))) message ??= isImage ? NEWS_MESSAGES.imageInvalidType : NEWS_MESSAGES.attachmentInvalidType
    else if (file.size > megabytesToBytes(rules.maxSizeMb)) message ??= isImage ? NEWS_MESSAGES.imageTooLarge : NEWS_MESSAGES.attachmentTooLarge
    else valid.push(file)
  }
  if (valid.length > room) message ??= NEWS_MESSAGES.tooManyFiles
  return { accepted: valid.slice(0, room), message }
}