import { z } from 'zod'
import { hasRichText } from '@app/utilities/hasRichText'
import type { PostQuickAddList } from '../types/Post.types'

/** The column sizes of Parish.Post and Parish.PostComment (script 095) and the rules of the API validators; the API is authoritative. */
export const POST_FIELD_LIMITS = Object.freeze({ title: 100, content: 5000, mediaLink: 250, comment: 500, tagsMax: 20 } as const)

/** The image rules of a blog (P59): JPEG or PNG of at most 2 MB. */
export const POST_FILE_LIMITS = Object.freeze({ maxSizeMb: 2, extensions: ['jpg', 'jpeg', 'png'], maxNameLength: 255 } as const)

/** The statuses of a post (the legacy Active / Inactive). */
export const POST_STATUS_OPTIONS = Object.freeze([{ value: 'active', label: 'Active' }, { value: 'inactive', label: 'Inactive' }] as const)

/** The texts of the form rules (the same as the API validators). */
export const POST_MESSAGES = Object.freeze({
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Must Be 100 Characters Or Fewer.',
  dateRequired: 'Date Is Required.',
  categoryRequired: 'Category Is Required.',
  tagsTooMany: 'At Most 20 Tags Can Be Chosen.',
  mediaLinkInvalid: 'Media Link Must Be A Valid Web Address.',
  mediaLinkTooLong: 'Media Link Must Be 250 Characters Or Fewer.',
  fileNameTooLong: 'File Name Must Be 255 Characters Or Fewer.',
  contentRequired: 'Content Is Required.',
  contentTooLong: 'Content Must Be 5000 Characters Or Fewer.',
  statusRequired: 'Status Is Required.',
  commentRequired: 'Comment Is Required.',
  commentTooLong: 'Comment Must Be 500 Characters Or Fewer.',
  categoryNameRequired: 'Category Is Required.',
  tagNameRequired: 'Tag Is Required.',
  listNameTooLong: 'Name Is Too Long.',
} as const)

/** The name of a category or tag added with a + (`SupportDataLimits`: 100, the columns of Parish.PostCategory and Parish.PostTag). */
export const POST_LIST_LIMITS = Object.freeze({ name: 100 } as const)

/** Rules of the quick add of a category or a tag (a preview of `SupportDataDTOValidator`; the API also refuses a duplicate name). */
export const postQuickAddSchema = (list: PostQuickAddList) => z.object({
  name: z.string().trim().min(1, list === 'category' ? POST_MESSAGES.categoryNameRequired : POST_MESSAGES.tagNameRequired).max(POST_LIST_LIMITS.name, POST_MESSAGES.listNameTooLong),
})

/** An absolute http or https address (the API checks the same with `Uri`). */
const WEB_ADDRESS = /^https?:\/\/[^\s/$.?#].[^\s]*$/i

/** The schema of the post form. */
export const postSchema = z.object({
  title: z.string().trim().min(1, POST_MESSAGES.titleRequired).max(POST_FIELD_LIMITS.title, POST_MESSAGES.titleTooLong),
  postDate: z.string().min(1, POST_MESSAGES.dateRequired),
  categoryId: z.string().min(1, POST_MESSAGES.categoryRequired),
  tagIds: z.array(z.string()).max(POST_FIELD_LIMITS.tagsMax, POST_MESSAGES.tagsTooMany),
  mediaLink: z.string().trim().max(POST_FIELD_LIMITS.mediaLink, POST_MESSAGES.mediaLinkTooLong).refine((value) => value === '' || WEB_ADDRESS.test(value), POST_MESSAGES.mediaLinkInvalid),
  content: z.string().trim().max(POST_FIELD_LIMITS.content, POST_MESSAGES.contentTooLong).refine(hasRichText, POST_MESSAGES.contentRequired),
  status: z.string().min(1, POST_MESSAGES.statusRequired),
  image: z.array(z.instanceof(File)).refine((files) => files.every((file) => file.name.length <= POST_FILE_LIMITS.maxNameLength), POST_MESSAGES.fileNameTooLong),
  removeImage: z.boolean(),
})

/** The schema of a comment. */
export const postCommentSchema = z.object({
  comment: z.string().trim().min(1, POST_MESSAGES.commentRequired).max(POST_FIELD_LIMITS.comment, POST_MESSAGES.commentTooLong),
})