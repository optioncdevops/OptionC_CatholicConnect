import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, ProgressBar } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { useDeleteNews, useNewsList, useNewsOptions } from '../hooks/useNews'
import type { NewsFilters, NewsRow } from '../types/News.types'
import { INITIAL_NEWS_FILTERS, lookupOptions, newsReach, newsStatusName, newsStatusTone, newsTypeName, toNewsQuery } from '../utils/newsUtils'
import { NEWS_STATUS_OPTIONS } from '../validators/News.validator'

const PAGE_TITLE = 'News'

/**
 * News (`/news`, menu feature News 59, a top-level item): the diocese items of the diocese (every status for a Read/Write role, the live ones otherwise);
 * paged, searched (prefix of the title) and sorted on the server (`newsDate`, latest first, `title`, `publishAt`, `status`), with the Category and Status
 * filters. Edit and Delete only where the API says `isEditable`.
 */
export default function NewsListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/news')
  const options = useNewsOptions()
  const remove = useDeleteNews()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<NewsFilters>(INITIAL_NEWS_FILTERS)
  const [toDelete, setToDelete] = useState<NewsRow | null>(null)
  const { data, isLoading, isFetching, error } = useNewsList(toNewsQuery(filters, state))
  //#endregion

  //#region Functions
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  //#endregion

  //#region Handlers
  const changeFilter = (key: keyof NewsFilters) => (value: string | null) => {
    setFilters((current) => ({ ...current, [key]: value ?? '' }))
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
  const columns = useMemo<ColumnDef<NewsRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName', enableSorting: false },
    { id: 'newsType', header: 'Type', accessorFn: (row) => newsTypeName(row.newsType), enableSorting: false },
    { id: 'newsDate', header: 'News Date', accessorFn: (row) => formatDate(row.newsDate) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => newsStatusName(row.status),
      cell: ({ row }) => <Badge tone={newsStatusTone(row.original.status)} dot>{newsStatusName(row.original.status)}</Badge>,
    },
    { id: 'publishAt', header: 'Publish At', accessorFn: (row) => formatDateTime(row.publishAt) },
    { id: 'featured', header: 'Featured', accessorFn: (row) => (row.isFeatured ? 'Yes' : 'No'), enableSorting: false },
    {
      id: 'viewed',
      header: 'Viewed',
      accessorFn: (row) => newsReach(row)?.text ?? '-',
      enableSorting: false,
      cell: ({ row }) => {
        const reach = newsReach(row.original)
        return reach ? <ProgressBar value={reach.percent} label={`${String(reach.viewed)} / ${String(reach.audience)}`} showValue tone="success" /> : '-'
      },
    },
    actionsColumn<NewsRow>((row) => [
      { key: 'view', id: 'menuItemViewNews', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/view-news', { state: { id: row.id } }) } },
      ...(access.canWrite && row.isEditable
        ? [
            { key: 'edit', id: 'menuItemEditNews', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-news', { state: { id: row.id } }) } },
            { key: 'delete', id: 'menuItemDeleteNews', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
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
            <Button id="btnAddNews" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-news') }}>Add News</Button>
          </Show>
        }
      />
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar fit>
        <Select id="filterNewsCategory" label="Category" placeholder="All" value={filters.categoryId} onChange={changeFilter('categoryId')} options={categories} />
        <Select id="filterNewsStatus" label="Status" placeholder="All" value={filters.status} onChange={changeFilter('status')} options={NEWS_STATUS_OPTIONS} searchable={false} />
      </FilterBar>
      <DataTable
        id="tblNews"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="news"
        emptyTitle="No News Found"
        emptyDescription={access.canWrite ? 'Try a different search or filter, or add the first news item.' : 'Try a different search or filter.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteNews"
        open={toDelete !== null}
        title="Delete News"
        message="Are you sure to delete this News? This cannot be undone."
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
