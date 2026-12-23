import { useMemo, useState } from 'react'
import { Eye, Pencil, Play, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, TextLink } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteSong, useSongCategories, useSongs } from '../hooks/useSongs'
import type { SongRow } from '../types/Song.types'
import { songCategoryOptions, songLinkLabel, toSongQuery } from '../utils/songUtils'

const PAGE_TITLE = 'Song Library'

/** By song name, until the person sorts another way. */
const INITIAL_STATE: TableState = { ...INITIAL_TABLE_STATE, sorting: [{ id: 'title', desc: false }] }

/**
 * Song Library (legacy `song-library`): the songs of the parish in one table, paged, searched (prefix of the name) and sorted (`title`, `category`) on the
 * server, with a category filter. A song is a name, a category, a link and lyrics (no file, as in the legacy); the link opens in a new tab.
 */
export default function SongListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/song-library')
  const categories = useSongCategories()
  const remove = useDeleteSong()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_STATE)
  const [categoryId, setCategoryId] = useState('')
  const [toDelete, setToDelete] = useState<SongRow | null>(null)
  const { data, isLoading, isFetching, error } = useSongs(toSongQuery(categoryId, state))
  //#endregion

  //#region Handlers
  const filterCategory = (value: string | null) => {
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
    { id: 'title', header: 'Song Name', accessorKey: 'title' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName' },
    {
      id: 'link',
      header: 'Song Link',
      accessorKey: 'link',
      enableSorting: false,
      cell: ({ row }) => (row.original.link ? <TextLink id={`lnkSong${intToText(row.original.id)}`} href={row.original.link}>{songLinkLabel(row.original.link)}</TextLink> : '-'),
    },
    actionsColumn<SongRow>((row) => [
      ...(row.link ? [{ key: 'play', id: 'menuItemPlaySong', label: 'Play Song', icon: <Icon as={Play} />, onSelect: () => { openInNewTab(row.link) } }] : []),
      { key: 'edit', id: 'menuItemEditSong', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={access.canWrite ? Pencil : Eye} />, onSelect: () => { void navigate('/edit-song', { state: { id: row.id } }) } },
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
        actions={access.canWrite
          ? <Button id="btnAddSong" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-song') }}>Add Song</Button>
          : undefined}
      />
      <Show when={error ?? categories.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? categories.error)}</Alert>
      </Show>
      <DataTable
        id="tblSongs"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="song-library"
        emptyTitle="No Songs Found"
        emptyDescription={state.search !== '' || categoryId !== '' ? 'Try a different search or category.' : access.canWrite ? 'Add the first song for your parish.' : 'No song is added yet.'}
        filters={<Select id="filterSongCategory" label="Category" placeholder="All" value={categoryId} onChange={filterCategory} options={songCategoryOptions(categories.data ?? [])} />}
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
