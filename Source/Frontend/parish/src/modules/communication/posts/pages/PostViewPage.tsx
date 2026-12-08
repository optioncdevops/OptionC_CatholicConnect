import { useMemo, useState } from 'react'
import { ArrowLeft, ExternalLink, MessageSquarePlus, Pencil, ThumbsDown, ThumbsUp, Trash2 } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PageSpinner, RichTextView, SecondaryCard } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { useDeleteComment, usePost, useReact } from '../hooks/usePosts'
import type { PostComment, PostKind } from '../types/Post.types'
import { POST_KINDS, postStateFrom } from '../utils/postUtils'
import { CommentDialog } from './partials/CommentDialog'
import { PostImage } from './partials/PostImage'

/** One blog or forum post (`/post`, `{ kind, id }` in `location.state`). */
export default function PostViewPage() {
  const { state } = useLocation()
  const route = postStateFrom(state)
  if (route?.id === undefined) return <Navigate to="/blogs" replace />
  return <PostView key={`${route.kind}-${String(route.id)}`} kind={route.kind} id={route.id} />
}

/**
 * The post read only with its reactions and comments (legacy `ShowBlogDetails`, `ShowForumDetails`): Like and Dislike (one per user; pressing the chosen one
 * again clears it), the comments newest first with Add Comment, Edit for the author and Delete for the author, the Admin and the Pastor (P59). A user with
 * Read Only on the page comments and reacts.
 */
function PostView({ kind, id }: { kind: PostKind; id: number }) {
  //#region Hooks
  const navigate = useNavigate()
  const config = POST_KINDS[kind]
  const post = usePost(kind, id)
  const react = useReact(kind)
  const removeComment = useDeleteComment(kind)
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editing, setEditing] = useState<PostComment>()
  const [toDelete, setToDelete] = useState<PostComment | null>(null)
  //#endregion

  //#region Handlers
  const pageTitle = config.single
  const choose = (isLike: boolean) => {
    const current = post.data?.myReaction
    const same = (isLike && current === 1) || (!isLike && current === 0)
    react.mutate({ postId: id, isLike: same ? null : isLike }, { onSuccess: (result) => { notify.result(pageTitle, result) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    removeComment.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PostComment>[]>(() => [
    { id: 'comment', header: 'Comment', accessorKey: 'comment', enableSorting: false },
    { id: 'author', header: 'Posted By', accessorFn: (row) => row.authorName ?? '-', enableSorting: false },
    { id: 'createdAt', header: 'Posted At', accessorFn: (row) => formatDateTime(row.createdAt), enableSorting: false },
    actionsColumn<PostComment>((row) => [
      ...(row.canEdit ? [{ key: 'edit', id: 'menuItemEditComment', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row); setDialogOpen(true) } }] : []),
      ...(row.canDelete ? [{ key: 'delete', id: 'menuItemDeleteComment', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }] : []),
    ]),
  ], [])
  //#endregion

  //#region Render
  if (post.isLoading) return <PageSpinner />
  if (post.error || !post.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(post.error)}</Alert>
  const data = post.data

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={data.title}
        description={`${data.categoryName}, ${formatDate(data.postDate)}, by ${data.authorName ?? '-'}${data.isActive ? '' : ' (Inactive)'}`}
        actions={<Button id="btnBackToPosts" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(config.menuPath) }}>Back</Button>}
      />
      <PagePanel>
        <Show when={data.hasImage}>
          <PostImage kind={kind} postId={data.id} name={data.imageOriginalName ?? data.title} />
        </Show>
        <SecondaryCard title={config.single}>
          <Stack gap={3}>
            <RichTextView id="txtPostContent" value={data.content} />
            <Show when={data.tags.length > 0}>
              <Text id="txtPostTags" tone="muted">{`Tags: ${data.tags.map((tag) => tag.name).join(', ')}`}</Text>
            </Show>
            <Show when={data.mediaLink}>
              <Button id="btnOpenMediaLink" variant="outline" startIcon={<Icon as={ExternalLink} />} onClick={() => { window.open(data.mediaLink ?? '', '_blank', 'noopener,noreferrer') }}>Open Media Link</Button>
            </Show>
            <Row gap={2}>
              <Button id="btnLikePost" variant={data.myReaction === 1 ? 'primary' : 'outline'} startIcon={<Icon as={ThumbsUp} />} loading={react.isPending} onClick={() => { choose(true) }}>{`Like (${String(data.likeCount)})`}</Button>
              <Button id="btnDislikePost" variant={data.myReaction === 0 ? 'primary' : 'outline'} startIcon={<Icon as={ThumbsDown} />} loading={react.isPending} onClick={() => { choose(false) }}>{`Dislike (${String(data.dislikeCount)})`}</Button>
            </Row>
          </Stack>
        </SecondaryCard>
        <SecondaryCard title="Comments">
          <DataTable level="tertiary"
            id="tblPostComments"
            columns={columns}
            data={data.comments}
            getRowId={(row) => String(row.id)}
            searchable={false}
            columnMenu={false}
            emptyTitle="No Comments Yet"
            emptyDescription="Be the first to comment."
            toolbarActions={<Button id="btnAddComment" startIcon={<Icon as={MessageSquarePlus} />} onClick={() => { setEditing(undefined); setDialogOpen(true) }}>Add Comment</Button>}
          />
        </SecondaryCard>
      </PagePanel>
      <Show when={dialogOpen}>
        <CommentDialog kind={kind} postId={data.id} comment={editing} pageTitle={pageTitle} onClose={() => { setDialogOpen(false); setEditing(undefined) }} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteComment"
        open={toDelete !== null}
        title="Delete Comment"
        message="Are you sure to delete this Comment? This cannot be undone."
        confirmLabel="Delete"
        tone="danger"
        loading={removeComment.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}