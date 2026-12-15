import type { TableState } from '@app/components/dataTable'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Post, PostFormValues, PostInput, PostKind, PostLookup, PostQuery, PostQuickAddList, PostRouteState } from '../types/Post.types'

/** The lists a + of the post form adds to: the Data Acquisition list (`SupportData` id of the Parish API: 6 category, 7 tag) and the ids and texts of its button and dialog. */
export const POST_QUICK_ADDS: Readonly<Record<PostQuickAddList, { supportDataId: number; buttonId: string; dialogId: string; title: string; label: string; placeholder: string }>> = Object.freeze({
  category: { supportDataId: 6, buttonId: 'ibtnAddPostCategory', dialogId: 'dlgAddPostCategory', title: 'Add Category', label: 'Category', placeholder: 'Enter category' },
  tag: { supportDataId: 7, buttonId: 'ibtnAddPostTag', dialogId: 'dlgAddPostTag', title: 'Add Tag', label: 'Tag', placeholder: 'Enter tag' },
})

/** What a kind fixes: the API controllers, the page whose right applies, the words of the titles. */
export const POST_KINDS: Record<PostKind, { controller: 'Blog' | 'Forum'; interaction: 'BlogInteraction' | 'ForumInteraction'; menuPath: string; plural: string; single: string }> = {
  blog: { controller: 'Blog', interaction: 'BlogInteraction', menuPath: '/blogs', plural: 'Blogs', single: 'Blog' },
  forum: { controller: 'Forum', interaction: 'ForumInteraction', menuPath: '/forums', plural: 'Forums', single: 'Forum' },
}

const KINDS: PostKind[] = ['blog', 'forum']

/** The kind of a list path (`/blogs`, `/forums`), or `undefined`. */
export const postKindOfPath = (pathname: string): PostKind | undefined => KINDS.find((kind) => POST_KINDS[kind].menuPath === pathname)

/** The state the form and the view received (`{ kind, id }`), or `undefined` when it is missing or broken. */
export const postStateFrom = (state: unknown): PostRouteState | undefined => {
  if (typeof state !== 'object' || state === null || !('kind' in state)) return undefined
  const kind = KINDS.find((item) => item === state.kind)
  if (!kind) return undefined
  return { kind, id: 'id' in state && typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined }
}

/** The query of the grid: the table state and the category and tag filters (id texts, `''` for every one). */
export const toPostQuery = (categoryId: string, tagId: string, state: TableState): PostQuery => ({
  categoryId: toPositiveInt(categoryId),
  tagId: toPositiveInt(tagId),
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The options of a lookup select, with the post count when there is one (`News (3)`). */
export const lookupOptions = (items: PostLookup[]) =>
  items.map((item) => ({ value: idToText(item.id), label: item.postCount === undefined ? item.name : `${item.name} (${String(item.postCount)})` }))

/** A new form: today's posts are Active. */
export const emptyPost = (): PostFormValues => ({
  title: '', postDate: '', categoryId: '', tagIds: [], mediaLink: '', content: '', status: 'active', image: [], removeImage: false,
})

/** Fills the edit form from the API row. */
export const toPostFormValues = (post: Post): PostFormValues => ({
  title: post.title,
  postDate: isoDatePart(post.postDate),
  categoryId: idToText(post.categoryId),
  tagIds: post.tags.map((tag) => idToText(tag.id)),
  mediaLink: post.mediaLink ?? '',
  content: post.content,
  status: post.isActive ? 'active' : 'inactive',
  image: [],
  removeImage: false,
})

/** The multipart fields of a save. */
export const toPostInput = (id: number | undefined, v: PostFormValues): PostInput => ({
  id,
  title: v.title.trim(),
  postDate: v.postDate,
  categoryId: toPositiveInt(v.categoryId) ?? 0,
  tagIds: v.tagIds.map((tag) => toPositiveInt(tag)).filter((tag): tag is number => tag !== undefined),
  mediaLink: emptyToUndefined(v.mediaLink),
  content: v.content.trim(),
  isActive: v.status === 'active',
  image: v.image[0],
  removeImage: id !== undefined && v.removeImage && v.image.length === 0 ? true : undefined,
})