import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeletePost, usePostOptions, usePosts } from '../hooks/usePosts'
import type { PostKind, PostRow } from '../types/Post.types'
import { POST_KINDS, lookupOptions, postKindOfPath, toPostQuery } from '../utils/postUtils'

/** Blogs (`/blogs`) and Forums (`/forums`); keyed by the kind, so the other kind starts fresh. */
export default function PostListPage() {
  const { pathname } = useLocation()
  const kind = postKindOfPath(pathname)
  if (!kind) return <Navigate to="/" replace />
  return <PostList key={kind} kind={kind} />
}

/**
 * The posts of one kind (legacy `view-blog-details`, `view-forum-details`): paged, searched (prefix of the title) and sorted on the server (`postDate`, latest
 * first, `title`), filtered by a category and a tag of the Data Acquisition lists (the legacy sidebar, with the post counts); View opens the post with its
 * comments and reactions.
 */
function PostList({ kind }: { kind: PostKind }) {
  //#region Hooks
  const navigate = useNavigate()
  const config = POST_KINDS[kind]
  const access = useFeatureAccess(config.menuPath)
  const options = usePostOptions(kind)
  const remove = useDeletePost(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [categoryId, setCategoryId] = useState('')
  const [tagId, setTagId] = useState('')
  const [toDelete, setToDelete] = useState<PostRow | null>(null)
  const { data, isLoading, isFetching, error } = usePosts(kind, toPostQuery(categoryId, tagId, state))
  //#endregion

  //#region Handlers
  const changeCategory = (value: string | null) => { setCategoryId(value ?? ''); setState((current) => ({ ...current, pageIndex: 0 })) }
  const changeTag = (value: string | null) => { setTagId(value ?? ''); setState((current) => ({ ...current, pageIndex: 0 })) }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(config.plural, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(config.plural, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PostRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'postDate', header: 'Date', accessorFn: (row) => formatDate(row.postDate) },
    { id: 'category', header: 'Category', accessorKey: 'categoryName', enableSorting: false },
    { id: 'author', header: 'Posted By', accessorFn: (row) => row.authorName ?? '-', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), enableSorting: false },
    { id: 'reactions', header: 'Likes / Dislikes', accessorFn: (row) => `${String(row.likeCount)} / ${String(row.dislikeCount)}`, enableSorting: false },
    { id: 'comments', header: 'Comments', accessorKey: 'commentCount', enableSorting: false },
    actionsColumn<PostRow>((row) => [
      { key: 'view', id: 'menuItemViewPost', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/post', { state: { kind, id: row.id } }) } },
      ...(access.canWrite
        ? [
            { key: 'edit', id: 'menuItemEditPost', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-post', { state: { kind, id: row.id } }) } },
            { key: 'delete', id: 'menuItemDeletePost', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
  ], [navigate, access.canWrite, kind])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={config.plural}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddPost" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-post', { state: { kind } }) }}>{`Add ${config.single}`}</Button>
          </Show>
        }
      />
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={config.plural}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterPostCategory" label="Category" placeholder="All" value={categoryId} onChange={changeCategory} options={lookupOptions(options.data?.categories ?? [])} />
        <Select id="filterPostTag" label="Tag" placeholder="All" value={tagId} onChange={changeTag} options={lookupOptions(options.data?.tags ?? [])} />
      </FilterBar>
      <DataTable
        id="tblPosts"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/post', { state: { kind, id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName={config.plural.toLowerCase()}
        emptyTitle={`No ${config.plural} Found`}
        emptyDescription={access.canWrite ? 'Try a different search or filter, or add the first one.' : 'Try a different search or filter.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeletePost"
        open={toDelete !== null}
        title={`Delete ${config.single}`}
        message={`Are you sure to delete this ${config.single}? This cannot be undone.`}
        recordName={toDelete?.title}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}