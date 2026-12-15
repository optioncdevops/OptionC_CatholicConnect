import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { postService } from '../services/postService'
import type { PostInput, PostKind, PostQuery, PostSupportDataInput } from '../types/Post.types'

/** Query keys of the Posts module; the list key holds the kind and the whole query. */
export const postKeys = {
  all: ['posts'] as const,
  list: (kind: PostKind, query: PostQuery) => ['posts', kind, 'list', query] as const,
  detail: (kind: PostKind, id: number) => ['posts', kind, 'detail', id] as const,
  options: (kind: PostKind) => ['posts', kind, 'options'] as const,
  image: (kind: PostKind, id: number) => ['posts', kind, 'image', id] as const,
}

const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: postKeys.all })
}

export const usePosts = (kind: PostKind, query: PostQuery) =>
  useQuery({ queryKey: postKeys.list(kind, query), queryFn: () => postService.list(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One post with its tags and comments. */
export const usePost = (kind: PostKind, id: number | undefined) =>
  useQuery({ queryKey: postKeys.detail(kind, id ?? 0), queryFn: () => postService.get(kind, id ?? 0), select: (result) => result.data, enabled: id !== undefined })

export const usePostOptions = (kind: PostKind) =>
  useQuery({ queryKey: postKeys.options(kind), queryFn: () => postService.options(kind), select: (result) => result.data })

/** The image of a blog as a `Blob` (only when it has one). */
export const usePostImage = (kind: PostKind, id: number, enabled: boolean) =>
  useQuery({ queryKey: postKeys.image(kind, id), queryFn: () => postService.image(kind, id), enabled })

/** A quick add of a category or tag: blogs and forums share the lists, so both option lists are fetched again before it answers and the page can select the new row. */
export function useCreatePostSupportData() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: PostSupportDataInput): Promise<ApiResult<number>> => postService.createSupportData(input),
    onSuccess: () => Promise.all([client.invalidateQueries({ queryKey: postKeys.options('blog') }), client.invalidateQueries({ queryKey: postKeys.options('forum') })]),
  })
}

export function useSavePost(kind: PostKind) {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: PostInput): Promise<ApiResult<number | null>> => postService.save(kind, input), onSuccess: refresh })
}

export function useDeletePost(kind: PostKind) {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => postService.remove(kind, id), onSuccess: refresh })
}

export function useSaveComment(kind: PostKind) {
  const refresh = useRefresh()
  return useMutation({
    mutationFn: ({ postId, id, comment }: { postId: number; id?: number; comment: string }): Promise<ApiResult<number | null>> =>
      id === undefined ? postService.addComment(kind, postId, comment) : postService.updateComment(kind, id, comment),
    onSuccess: refresh,
  })
}

export function useDeleteComment(kind: PostKind) {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => postService.removeComment(kind, id), onSuccess: refresh })
}

/** A like or a dislike (`isLike` true / false), or clearing it (`null`). */
export function useReact(kind: PostKind) {
  const refresh = useRefresh()
  return useMutation({
    mutationFn: ({ postId, isLike }: { postId: number; isLike: boolean | null }): Promise<ApiResult<null>> =>
      isLike === null ? postService.clearReaction(kind, postId) : postService.react(kind, postId, isLike),
    onSuccess: refresh,
  })
}