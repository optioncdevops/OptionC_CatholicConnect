import { useMemo, useState } from 'react'
import { Ban, Eye, Mail, Send, ThumbsDown } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { PageHeader, PagePanel, Stack, Text } from '@app/components/layout'
import { Badge, Tabs, Icon } from '@app/components/ui'
import { useMyInvitations } from '../hooks/useInvitations'
import type { MyInvitationFilters, MyInvitationRow } from '../types/Invitation.types'
import {
  INITIAL_INVITATION_FILTERS, INVITATION_PATHS, instantText, invitationRowId, invitationStatusName, invitationStatusTone, jobPagePath, messageLines, toMyInvitationQuery, withinPageSize,
} from '../utils/invitationUtils'
import { INVITATION_HINTS, INVITATION_SHOW_OPTIONS, INVITATION_TAB, SHOW_PENDING } from '../validators/Invitation.validator'
import { BlockedEmployerTable } from './partials/BlockedEmployerTable'
import { DeclineInvitationModal } from './partials/DeclineInvitationModal'

const PAGE_TITLE = 'My Invitations'

/** The tabs of the page. */
const TABS = [
  { key: INVITATION_TAB.invitations, id: 'tabInvitations', label: 'Invitations', icon: <Icon as={Mail} /> },
  { key: INVITATION_TAB.blocked, id: 'tabBlockedEmployers', label: 'Blocked Employers', icon: <Icon as={Ban} /> },
]

/**
 * My Invitations (`/invitations`, Job Seekers only; PHASE.md JP7 T5, D7-12, D7-18): the invitations to apply received, newest first, Pending only or all,
 * paged on the server (reading them marks the invitation notices read). Row actions: View Job (`/job?id=`, only while the job is visible), Apply
 * (`/apply-job` with the job id in `location.state`) and Not Interested (both only while the invitation can be answered). The Blocked Employers tab lists
 * the employers the person blocked, with Unblock.
 */
export default function InvitationListPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [tab, setTab] = useState<string>(INVITATION_TAB.invitations)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<MyInvitationFilters>(INITIAL_INVITATION_FILTERS)
  const [toDecline, setToDecline] = useState<MyInvitationRow | null>(null)
  const list = useMyInvitations(toMyInvitationQuery(filters, state))
  //#endregion

  //#region Handlers
  const changeShow = (value: string | null) => {
    setFilters({ show: value ?? SHOW_PENDING })
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MyInvitationRow>[]>(() => {
    const rowActions = (row: MyInvitationRow): RowActionItem[] => [
      ...(row.canViewJob ? [{ key: 'view', id: 'menuItemViewInvitedJob', label: 'View Job', icon: <Icon as={Eye} />, onSelect: () => { void navigate(jobPagePath(row.jobId)) } }] : []),
      ...(row.canAnswer
        ? [
            { key: 'apply', id: 'menuItemApplyInvitedJob', label: 'Apply', icon: <Icon as={Send} />, onSelect: () => { void navigate(INVITATION_PATHS.apply, { state: { jobId: row.jobId } }) } },
            { key: 'decline', id: 'menuItemDeclineInvitation', label: 'Not Interested', icon: <Icon as={ThumbsDown} />, onSelect: () => { setToDecline(row) } },
          ]
        : []),
    ]
    return [
      {
        id: 'jobTitle',
        header: 'Job',
        accessorKey: 'jobTitle',
        enableSorting: false,
        cell: ({ row }) => (
          <Stack gap={1}>
            <Text weight="semibold" breakWords>{row.original.jobTitle}</Text>
            <Text tone="muted" breakWords>{row.original.hiringName}</Text>
          </Stack>
        ),
      },
      { id: 'employerName', header: 'Employer', accessorKey: 'employerName', enableSorting: false, cell: ({ row }) => <Text breakWords>{row.original.employerName}</Text> },
      {
        id: 'message',
        header: 'Message',
        accessorFn: (row) => row.message ?? '',
        enableSorting: false,
        cell: ({ row }) => (
          <Stack gap={0}>
            {messageLines(row.original.message).map((line, index) => <Text key={`${String(index)}-${line}`} breakWords>{line}</Text>)}
          </Stack>
        ),
      },
      { id: 'sentAt', header: 'Sent', accessorFn: (row) => instantText(row.sentAt), enableSorting: false },
      {
        id: 'status',
        header: 'Status',
        accessorFn: (row) => invitationStatusName(row.status),
        enableSorting: false,
        cell: ({ row }) => <Badge tone={invitationStatusTone(row.original.status)} dot>{invitationStatusName(row.original.status)}</Badge>,
      },
      actionsColumn<MyInvitationRow>(rowActions, (row) => row.jobTitle),
    ]
  }, [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description={INVITATION_HINTS.list} />
      <PagePanel>
        <Tabs id="navInvitations" items={TABS} value={tab} onChange={setTab} />
        {tab === INVITATION_TAB.invitations ? (
          <DataTable
            id="tblMyInvitations"
            columns={columns}
            data={list.data?.items ?? []}
            getRowId={invitationRowId}
            loading={list.isLoading || list.isFetching}
            error={list.error ? errorMessage(list.error) : null}
            onRetry={() => { void list.refetch() }}
            searchable={false}
            hidePrint
            columnMenu={false}
            filters={<Select id="filterInvitationShow" label="Show" value={filters.show} onChange={changeShow} options={INVITATION_SHOW_OPTIONS} searchable={false} clearable={false} />}
            emptyTitle="No Invitations"
            emptyDescription="Invitations to apply from employers show here."
            server={{ total: list.data?.totalCount ?? 0, state, onStateChange: (next) => { setState(withinPageSize(next)) } }}
          />
        ) : (
          <BlockedEmployerTable pageTitle={PAGE_TITLE} />
        )}
      </PagePanel>
      <DeclineInvitationModal invitation={toDecline} pageTitle={PAGE_TITLE} onClose={() => { setToDecline(null) }} />
    </Stack>
  )
  //#endregion
}
