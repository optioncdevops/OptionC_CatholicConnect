import { useMemo, useState } from 'react'
import { Eye, Undo2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import type { FieldOption } from '@app/components/formControls'
import { Select } from '@app/components/formControls'
import { PageHeader, Stack, Text } from '@app/components/layout'
import { Badge, ConfirmDialog, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useSentInvitations, useTalentJobs, useWithdrawInvitation } from '../hooks/useTalent'
import type { SentInvitationFilters, SentInvitationRow } from '../types/Talent.types'
import {
  INITIAL_SENT_FILTERS, TALENT_PATHS, instantText, invitationStatusName, invitationStatusTone, jobPickerOptions, sentRowId, toJobPickerQuery, toSentQuery, withinPageSize,
} from '../utils/talentUtils'
import { DEFAULT_SENT_SORT, INVITATION_STATUS_OPTIONS, SENT_SORT_OPTIONS, TALENT_HINTS } from '../validators/Talent.validator'

const PAGE_TITLE = 'Sent Invitations'

/**
 * Sent Invitations (`/sent-invitations`, posters only; PHASE.md JP7 T4, D7-12): the invitations of the poster's unit (every poster of the unit shares them),
 * filtered by job (searched on the server through `Job/GetMyJobs`) and status, searched by name, sorted and paged on the server. Row actions: View Profile
 * (the person's id in `location.state`; a person no longer in reach shows the API's 404 there) and Withdraw (Pending only, after a confirmation).
 */
export default function SentInvitationsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const withdraw = useWithdrawInvitation()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<SentInvitationFilters>(INITIAL_SENT_FILTERS)
  const [chosenJob, setChosenJob] = useState<FieldOption | null>(null)
  const [jobSearch, setJobSearch] = useState('')
  const [toWithdraw, setToWithdraw] = useState<SentInvitationRow | null>(null)
  const debouncedJobSearch = useDebounce(jobSearch, appConfig.searchDebounceMs)
  const jobs = useTalentJobs(toJobPickerQuery(debouncedJobSearch))
  const list = useSentInvitations(toSentQuery(filters, state))
  //#endregion

  //#region Functions
  const jobOptions = useMemo(() => jobPickerOptions(jobs.data, chosenJob), [jobs.data, chosenJob])
  //#endregion

  //#region Handlers
  /** A filter change returns to the first page. */
  const changeFilter = (name: keyof SentInvitationFilters, value: string) => {
    setFilters((current) => ({ ...current, [name]: value }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const changeJob = (value: string | null) => {
    setChosenJob(jobOptions.find((option) => option.value === value) ?? null)
    changeFilter('jobId', value ?? '')
  }

  const confirmWithdraw = () => {
    if (!toWithdraw) return
    withdraw.mutate(toWithdraw.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToWithdraw(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToWithdraw(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SentInvitationRow>[]>(() => {
    const rowActions = (row: SentInvitationRow): RowActionItem[] => [
      { key: 'view', id: 'menuItemViewInvitedProfile', label: 'View Profile', icon: <Icon as={Eye} />, onSelect: () => { void navigate(TALENT_PATHS.profile, { state: { id: row.seekerId } }) } },
      ...(row.canWithdraw ? [{ key: 'withdraw', id: 'menuItemWithdrawInvitation', label: 'Withdraw', icon: <Icon as={Undo2} />, tone: 'danger' as const, onSelect: () => { setToWithdraw(row) } }] : []),
    ]
    return [
      { id: 'seekerName', header: 'Person', accessorKey: 'seekerName', enableSorting: false, cell: ({ row }) => <Text weight="semibold" breakWords>{row.original.seekerName}</Text> },
      { id: 'jobTitle', header: 'Job', accessorKey: 'jobTitle', enableSorting: false, cell: ({ row }) => <Text breakWords>{row.original.jobTitle}</Text> },
      { id: 'sentAt', header: 'Sent', accessorFn: (row) => instantText(row.sentAt), enableSorting: false },
      { id: 'sentByName', header: 'Sent By', accessorFn: (row) => row.sentByName ?? '-', enableSorting: false },
      {
        id: 'status',
        header: 'Status',
        accessorFn: (row) => invitationStatusName(row.status),
        enableSorting: false,
        cell: ({ row }) => <Badge tone={invitationStatusTone(row.original.status)} dot>{invitationStatusName(row.original.status)}</Badge>,
      },
      { id: 'answeredAt', header: 'Answered', accessorFn: (row) => instantText(row.answeredAt), enableSorting: false },
      actionsColumn<SentInvitationRow>(rowActions, (row) => row.seekerName),
    ]
  }, [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <DataTable
        id="tblSentInvitations"
        columns={columns}
        data={list.data?.items ?? []}
        getRowId={sentRowId}
        loading={list.isLoading || list.isFetching}
        error={list.error ? errorMessage(list.error) : null}
        onRetry={() => { void list.refetch() }}
        hidePrint
        columnMenu={false}
        filters={
          <>
            <Select id="filterSentInvitationJob" label="Job" placeholder="All" options={jobOptions} value={filters.jobId} onChange={changeJob} onSearch={setJobSearch} loading={jobs.isFetching} />
            <Select id="filterSentInvitationStatus" label="Status" placeholder="All" value={filters.status} onChange={(value) => { changeFilter('status', value ?? '') }} options={INVITATION_STATUS_OPTIONS} searchable={false} />
            <Select id="filterSentInvitationSort" label="Sort By" value={filters.sortBy} onChange={(value) => { changeFilter('sortBy', value ?? DEFAULT_SENT_SORT) }} options={SENT_SORT_OPTIONS} searchable={false} clearable={false} />
          </>
        }
        emptyTitle="No Invitations Found"
        emptyDescription="Invitations your team sends from Talent Search show here."
        server={{ total: list.data?.totalCount ?? 0, state, onStateChange: (next) => { setState(withinPageSize(next)) } }}
      />
      <ConfirmDialog
        id="dlgWithdrawInvitation"
        open={toWithdraw !== null}
        title="Withdraw Invitation"
        message={`Are you sure to withdraw this invitation? ${TALENT_HINTS.withdraw}`}
        confirmLabel="Withdraw"
        tone="danger"
        confirmIcon={<Icon as={Undo2} />}
        loading={withdraw.isPending}
        onConfirm={confirmWithdraw}
        onCancel={() => { setToWithdraw(null) }}
      />
    </Stack>
  )
  //#endregion
}
