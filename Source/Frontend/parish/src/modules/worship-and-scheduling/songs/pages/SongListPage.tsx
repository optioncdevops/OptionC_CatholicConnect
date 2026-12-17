import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, TextLink } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDeleteSong, useSongCategories, useSongs } from '../hooks/useSongs'
import type { SongRow } from '../types/Song.types'
import { songCategoryOptions, toSongQuery } from '../utils/songUtils'

const PAGE_TITLE = 'Song Library'

/**
 * Song Library (legacy `song-library`): the songs of the parish, paged, searched (prefix of the name) and sorted on the server (`title`, `category`), with a
 * category filter. A song is a name, a category, a link and lyrics (no file, as in the legacy).
 */
export default function SongListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/song-library')
  const categories = useSongCategories()
  const remove = useDeleteSong()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [categoryId, setCategoryId] = useState('')
  const [toDelete, setToDelete] = useState<SongRow | null>(null)
  const { data, isLoading, isFetching, error } = useSongs(toSongQuery(categoryId, state))
  //#endregion

  //#region Handlers
  const changeCategory = (value: string | null) => {
    setCategoryId(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SongRow>[]>(() => [
    { id: 'category', header: 'Category', accessorKey: 'categoryName' },
    { id: 'title', header: 'Song Name', accessorKey: 'title' },
    { id: 'link', header: 'Song Link', accessorFn: (row) => row.link || '-', enableSorting: false, cell: ({ row }) => (row.original.link ? <TextLink id={`lnkSong${String(row.original.id)}`} href={row.original.link}>{row.original.link}</TextLink> : '-') },
    actionsColumn<SongRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditSong' : 'menuItemViewSong', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={access.canWrite ? Pencil : Eye} />, onSelect: () => { void navigate('/edit-song', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteSong', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : []),
    ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddSong" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-song') }}>Add Song</Button>
          </Show>
        }
      />
      <Show when={error ?? categories.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? categories.error)}</Alert>
      </Show>
      <FilterBar>
        <Select
          id="filterSongCategory"
          label="Category"
          placeholder="All"
          value={categoryId}
          onChange={changeCategory}
          options={songCategoryOptions(categories.data ?? [])}
          hint="Clear the category to show every song."
        />
      </FilterBar>
      <DataTable
        id="tblSongs"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-song', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="song-library"
        emptyTitle="No Songs Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first song.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteSong"
        open={toDelete !== null}
        title="Delete Song"
        message="Are you sure to delete this Song? This cannot be undone."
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
