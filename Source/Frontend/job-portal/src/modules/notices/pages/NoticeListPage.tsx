import { useState } from 'react'
import { CheckCheck, Eye } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PageHeader, Row, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon } from '@app/components/ui'
import { isPosterRole } from '@app/config/app.config'
import { useSession } from '@app/stores/sessionStore'
import { useMarkAllNoticesRead, useMarkNoticeRead, useNoticeList } from '../hooks/useNotices'
import type { NoticeFilters, NoticeRow } from '../types/Notice.types'
import { INITIAL_NOTICE_FILTERS, noticeRowId, noticeTarget, noticeTimeText, toNoticeQuery, withinPageSize } from '../utils/noticeUtils'
import { NOTICE_FILTER_OPTIONS } from '../validators/Notice.validator'

const PAGE_TITLE = 'Notices'

/**
 * Notices (`/notices`, every portal role; PHASE.md JP5 F6, D5-11): the account's notices, newest first, paged on the server, with Unread Only and Mark All
 * As Read. The sentences come from the API unchanged. A row opens its target with the id in `location.state` (a poster's Applicants or Applicant Details,
 * a seeker's application details, the jobs of an alert (kind 9) or My Invitations (kind 10)) and marks the notice read.
 */
export default function NoticeListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const roleId = useSession((state) => state.user?.roleId)
  const markRead = useMarkNoticeRead()
  const markAllRead = useMarkAllNoticesRead()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<NoticeFilters>(INITIAL_NOTICE_FILTERS)
  const { data, isLoading, isFetching, error, refetch } = useNoticeList(toNoticeQuery(filters, state))
  const isPoster = isPosterRole(roleId)
  //#endregion

  //#region Handlers
  const open = (row: NoticeRow) => {
    const target = noticeTarget(row, isPoster)
    if (!row.isRead) markRead.mutate(row.id, { onError: (e) => { notify.failure(PAGE_TITLE, e) } })
    if (target) void navigate(target.path, { state: target.state })
  }

  const markOne = (row: NoticeRow) => {
    markRead.mutate(row.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const markAll = () => {
    markAllRead.mutate(undefined, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const changeFilter = (value: string | null) => {
    setFilters({ unreadOnly: value ?? '' })
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const rowActions = (row: NoticeRow): RowActionItem[] => [
    { key: 'open', id: 'menuItemOpenNotice', label: 'Open', icon: <Icon as={Eye} />, onSelect: () => { open(row) } },
    ...(row.isRead ? [] : [{ key: 'read', id: 'menuItemMarkNoticeRead', label: 'Mark As Read', icon: <Icon as={CheckCheck} />, onSelect: () => { markOne(row) } }]),
  ]
  const columns: ColumnDef<NoticeRow>[] = [
    {
      id: 'text',
      header: 'Notice',
      accessorKey: 'text',
      enableSorting: false,
      cell: ({ row }) => (
        <Row gap={2} wrap>
          {row.original.isRead ? null : <Badge tone="primary">New</Badge>}
          <Text weight={row.original.isRead ? 'normal' : 'semibold'} breakWords>{row.original.text}</Text>
        </Row>
      ),
    },
    { id: 'createdAt', header: 'When', accessorFn: (row) => noticeTimeText(row.createdAt), enableSorting: false },
    actionsColumn<NoticeRow>(rowActions, (row) => row.text),
  ]
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnMarkAllNoticesRead" variant="outline" startIcon={<Icon as={CheckCheck} />} loading={markAllRead.isPending} onClick={markAll}>Mark All As Read</Button>}
      />
      <DataTable
        id="tblNotices"
        columns={columns}
        data={data?.items ?? []}
        getRowId={noticeRowId}
        onRowClick={open}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : null}
        onRetry={() => { void refetch() }}
        searchable={false}
        hidePrint
        columnMenu={false}
        filters={<Select id="filterNoticeUnread" label="Show" placeholder="All" value={filters.unreadOnly} onChange={changeFilter} options={NOTICE_FILTER_OPTIONS} searchable={false} />}
        emptyTitle="No Notices"
        emptyDescription="New applications, messages, status changes, interviews and new jobs for your alerts show here."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: (next) => { setState(withinPageSize(next)) } }}
      />
    </Stack>
  )
  //#endregion
}
