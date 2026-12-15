import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The two kinds of post: a blog (menu feature 109) or a forum (110). */
export type PostKind = 'blog' | 'forum'

/** An id and a name with the number of live posts of the kind (a category or a tag of the sidebar). */
export interface PostLookup {
  id: number
  name: string
  postCount?: number
}

/** One row of the grid (`PostListResult`). */
export interface PostRow {
  id: number
  title: string
  postDate: string
  categoryId: number
  categoryName: string
  isActive: boolean
  authorName: string | null
  hasImage: boolean
  likeCount: number
  dislikeCount: number
  commentCount: number
}

/** One comment of a post (`PostCommentResult`). */
export interface PostComment {
  id: number
  comment: string
  authorName: string | null
  createdAt: string
  updatedAt: string | null
  canEdit: boolean
  canDelete: boolean
}

/** One post (`PostResult`); `myReaction` is 1 for a like, 0 for a dislike, null for none. */
export interface Post {
  id: number
  title: string
  postDate: string
  content: string
  mediaLink: string | null
  categoryId: number
  categoryName: string
  isActive: boolean
  imageOriginalName: string | null
  hasImage: boolean
  authorName: string | null
  likeCount: number
  dislikeCount: number
  myReaction: number | null
  tags: PostLookup[]
  comments: PostComment[]
}

/** The lists of the post form a + adds to (Blogs & Forums Category and Tag of Data Acquisition, shared by blogs and forums). */
export type PostQuickAddList = 'category' | 'tag'

/** The body of a quick add (Parish API `SupportData/SaveSupportData`): the Data Acquisition list and the name. */
export interface PostSupportDataInput {
  supportDataId: number
  name: string
}

/** The lists of the form and the filters: the categories and the tags with their post counts. */
export interface PostOptions {
  categories: PostLookup[]
  tags: PostLookup[]
}

/** The query of the grid: the page, a category and a tag. */
export interface PostQuery extends PageQuery {
  categoryId?: number
  tagId?: number
}

/** What the form and the view received in `location.state`: the kind and, for an edit or a view, the post. */
export interface PostRouteState {
  kind: PostKind
  id?: number
}

/** The values of the form; `image` holds a chosen image of a blog (none on an edit keeps the current one). */
export interface PostFormValues {
  title: string
  postDate: string
  categoryId: string
  tagIds: string[]
  mediaLink: string
  content: string
  status: string
  image: File[]
  removeImage: boolean
}

/** The multipart fields of `SavePost` / `UpdatePost`. */
export interface PostInput {
  id?: number
  title: string
  postDate: string
  categoryId: number
  tagIds: number[]
  mediaLink?: string
  content: string
  isActive: boolean
  image?: File
  removeImage?: boolean
}

/** The value of the comment box. */
export interface PostCommentFormValues {
  comment: string
}