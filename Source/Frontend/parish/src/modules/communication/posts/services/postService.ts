import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { Post, PostInput, PostKind, PostOptions, PostQuery, PostRow, PostSupportDataInput } from '../types/Post.types'
import { POST_KINDS } from '../utils/postUtils'

const route = (kind: PostKind, action: string) => apiPath('parish', POST_KINDS[kind].controller, action)
const interaction = (kind: PostKind, action: string) => apiPath('parish', POST_KINDS[kind].interaction, action)

/**
 * Blogs and forums (Parish API, `BlogController` / `ForumController` for the posts, features 109 and 110; `BlogInteractionController` /
 * `ForumInteractionController` for the comments and reactions, which a Read Only user may send, P59). A post save is multipart (the fields, the tags and the
 * image of a blog); the image is read back through the API.
 */
export const postService = {
  list: async (kind: PostKind, query: PostQuery): Promise<ApiResult<PagedResult<PostRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PostRow>>>(route(kind, 'GetPosts'), { params: query })),

  get: async (kind: PostKind, id: number): Promise<ApiResult<Post>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Post>>(route(kind, 'GetPost'), { params: { id } })),

  options: async (kind: PostKind): Promise<ApiResult<PostOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PostOptions>>(route(kind, 'GetPostOptions'))),

  /** Adds a category or a tag from a + of the form (`SupportData/SaveSupportData`, Data Acquisition write right); answers the new id. */
  createSupportData: async (input: PostSupportDataInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(apiPath('parish', 'SupportData', 'SaveSupportData'), input)),

  image: async (kind: PostKind, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route(kind, 'GetPostImage'), { params: { id }, responseType: 'blob' }),

  save: async (kind: PostKind, input: PostInput): Promise<ApiResult<number | null>> => {
    const body = toFormData({
      id: input.id, title: input.title, postDate: input.postDate, categoryId: input.categoryId, tagIds: input.tagIds, mediaLink: input.mediaLink,
      content: input.content, isActive: input.isActive, image: input.image, removeImage: input.removeImage,
    })
    return input.id === undefined
      ? unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind, 'SavePost'), body))
      : unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind, 'UpdatePost'), body))
  },

  remove: async (kind: PostKind, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind, 'DeletePost'), { params: { id } })),

  addComment: async (kind: PostKind, postId: number, comment: string): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(interaction(kind, 'SavePostComment'), { postId, comment })),

  updateComment: async (kind: PostKind, id: number, comment: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(interaction(kind, 'UpdatePostComment'), { id, comment })),

  removeComment: async (kind: PostKind, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(interaction(kind, 'DeletePostComment'), { params: { id } })),

  /** A like (`isLike` true) or a dislike, replacing the caller's previous one. */
  react: async (kind: PostKind, postId: number, isLike: boolean): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(interaction(kind, 'SavePostReaction'), { postId, isLike })),

  clearReaction: async (kind: PostKind, postId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(interaction(kind, 'DeletePostReaction'), { params: { postId } })),
}