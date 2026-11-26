import { useCallback, useMemo, useState } from 'react'
import { CircleCheck, CircleX, Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, MoreFilters, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteNewsletter, useNewsletterList, useNewsletterOptions, useSetCurrentNewsletter } from '../hooks/useNewsletter'
import type { NewsletterFilters, NewsletterRow } from '../types/Newsletter.types'
import {
  INITIAL_NEWSLETTER_FILTERS, clearMoreNewsletterFilters, countMoreNewsletterFilters, NEWSLETTERS_PATH, lookupOptions, newsletterStatusName, newsletterStatusTone, newsletterYearOptions,
  toNewsletterQuery,
} from '../utils/newsletterUtils'
import { NEWSLETTER_FEATURED_OPTIONS, NEWSLETTER_SOURCE_OPTIONS, NEWSLETTER_STATUS_OPTIONS } from '../validators/Newsletter.validator'
import { NewsletterCurrentIssues } from './partials/NewsletterCurrentIssues'

const PAGE_TITLE = 'Newsletter'

/**
 * Newsletter (`/newsletters`, menu feature 20 Newsletters under Communication 17): the Current Issues strip, then the archive of the parish's own issues (every status
 * for a Read/Write role, the live ones of the user's role otherwise) and the live diocese issues aimed at this parish and the user's role, shown read only with a
 * "Diocese" badge; paged, searched (prefix of the title) and sorted on the server (`issueDate`, latest first by default, `title`, `status`, `publishAt`), with the
 * Source, Publication, Year, Status and Featured filters. View opens the issue (its Open saves the file or opens the external link); Edit, Mark As Current and Delete only where the API
 * says `isEditable`.
 */
export default function NewsletterListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(NEWSLETTERS_PATH)
  const options = useNewsletterOptions()
  const remove = useDeleteNewsletter()
  const { mutate: markCurrent } = useSetCurrentNewsletter()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<NewsletterFilters>(INITIAL_NEWSLETTER_FILTERS)
  const [toDelete, setToDelete] = useState<NewsletterRow | null>(null)
  const { data, isLoading, isFetching, error } = useNewsletterList(toNewsletterQuery(filters, state))
  //#endregion

  //#region Functions
  const publications = useMemo(() => lookupOptions(options.data?.publications ?? []), [options.data])
  const years = useMemo(() => newsletterYearOptions(), [])
  //#endregion

  //#region Handlers
  const changeFilter = (key: keyof NewsletterFilters) => (value: string | null) => {
    setFilters((current) => ({ ...current, [key]: value ?? (key === 'source' ? INITIAL_NEWSLETTER_FILTERS.source : '') }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const clearMoreFilters = () => {
    setFilters(clearMoreNewsletterFilters)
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

  const toggleCurrent = useCallback((row: NewsletterRow) => {
    markCurrent({ id: row.id, isCurrent: !row.isCurrent }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }, [markCurrent])

  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<NewsletterRow>[]>(() => [
    {
      id: 'title',
      header: 'Title',
      accessorKey: 'title',
      cell: ({ row }) => (
        <Row gap={2} wrap>
          <Text as="span">{row.original.title}</Text>
          <Show when={row.original.isDiocese}><Badge tone="info">Diocese</Badge></Show>
        </Row>
      ),
    },
    { id: 'publication', header: 'Publication', accessorKey: 'publicationName', enableSorting: false },
    { id: 'issuePeriod', header: 'Issue Period', accessorFn: (row) => row.issuePeriod ?? '-', enableSorting: false },
    { id: 'issueDate', header: 'Issue Date', accessorFn: (row) => formatDate(row.issueDate) },
    {
      id: 'current',
      header: 'Current',
      accessorFn: (row) => (row.isCurrent ? 'Yes' : 'No'),
      cell: ({ row }) => (row.original.isCurrent ? <Badge tone="success">Current</Badge> : <Text as="span" tone="muted">-</Text>),
      enableSorting: false,
    },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => newsletterStatusName(row.status),
      cell: ({ row }) => <Badge tone={newsletterStatusTone(row.original.status)} dot>{newsletterStatusName(row.original.status)}</Badge>,
    },
    { id: 'featured', header: 'Featured', accessorFn: (row) => (row.isFeatured ? 'Yes' : 'No'), enableSorting: false },
    actionsColumn<NewsletterRow>((row) => [
      { key: 'view', id: 'menuItemViewNewsletter', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/view-newsletter', { state: { id: row.id } }) } },
      ...(access.canWrite && row.isEditable
        ? [
            { key: 'edit', id: 'menuItemEditNewsletter', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-newsletter', { state: { id: row.id } }) } },
            {
              key: 'current',
              id: row.isCurrent ? 'menuItemClearCurrentNewsletter' : 'menuItemMarkCurrentNewsletter',
              label: row.isCurrent ? 'Clear Current' : 'Mark As Current',
              icon: <Icon as={row.isCurrent ? CircleX : CircleCheck} />,
              onSelect: () => { toggleCurrent(row) },
            },
            { key: 'delete', id: 'menuItemDeleteNewsletter', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
  ], [navigate, access.canWrite, toggleCurrent])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddNewsletter" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-newsletter') }}>Add Newsletter</Button>
          </Show>
        }
      />
      <NewsletterCurrentIssues showSource />
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterNewsletterSource" label="Source" value={filters.source} onChange={changeFilter('source')} options={NEWSLETTER_SOURCE_OPTIONS} clearable={false} searchable={false} />
        <Select id="filterNewsletterPublication" label="Publication" placeholder="All" value={filters.publicationId} onChange={changeFilter('publicationId')} options={publications} />
        <Select id="filterNewsletterStatus" label="Status" placeholder="All" value={filters.status} onChange={changeFilter('status')} options={NEWSLETTER_STATUS_OPTIONS} searchable={false} />
        <MoreFilters id="btnMoreNewsletterFilters" activeCount={countMoreNewsletterFilters(filters)} onClear={clearMoreFilters}>
          <Select id="filterNewsletterYear" label="Year" placeholder="All" value={filters.year} onChange={changeFilter('year')} options={years} searchable={false} />
          <Select id="filterNewsletterFeatured" label="Featured" placeholder="All" value={filters.featured} onChange={changeFilter('featured')} options={NEWSLETTER_FEATURED_OPTIONS} searchable={false} />
        </MoreFilters>
      </FilterBar>
      <DataTable
        id="tblNewsletters"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/view-newsletter', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="newsletters"
        emptyTitle="No Newsletters Found"
        emptyDescription={access.canWrite ? 'Try a different search or filter, or add the first newsletter.' : 'Try a different search or filter.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteNewsletter"
        open={toDelete !== null}
        title="Delete Newsletter"
        message={toDelete ? `${toDelete.title} Will Be Deleted. This Cannot Be Undone.` : ''}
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
