import { useCallback, useMemo, useState, type ReactNode } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { AlertTriangle, ArrowLeft, Check, CheckCircle2, Eye, FileText, List, Plus, Send, Undo2, UserCheck, UserPlus } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useApplicationCounts, useApplications } from '../hooks/useAdmissions'
import type { AdmissionsTab, ApplicationRow } from '../types/Admissions.types'
import {
  ADMISSIONS_PATHS, ADMISSIONS_TABS, TAB_COUNT, isSentFromSponsor, pathLabel, sourceLabel, sponsorTypeLabel, sponsorTypeTone, statusLabel, statusTone, tabLabelWithCount, toApplicationQuery,
} from '../utils/admissionsUtils'
import { APPLICATION_STATUS } from '../validators/Admissions.validator'
import { ListDecisions, type ListDecisionTarget } from './partials/ListDecisions'

const PAGE_TITLE = 'Admissions'

const ADMISSION_TAB_ICONS: Record<string, ReactNode> = {
  All: <Icon as={List} />,
  New: <Icon as={UserPlus} />,
  'Missing Items': <Icon as={AlertTriangle} />,
  Ready: <Icon as={CheckCircle2} />,
  Accepted: <Icon as={UserCheck} />,
  Returned: <Icon as={ArrowLeft} />,
}

/**
 * Admissions: the applications of the seminary, paged, sorted and searched on the server, by status (New, Missing Items, Ready, Accepted, Returned).
 * Applications sent by a sponsor through Send To Seminary arrive with their papers; a paper application is added here. The review page accepts or returns it.
 */
export default function AdmissionsListPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [tab, setTab] = useState<AdmissionsTab>('all')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [deciding, setDeciding] = useState<ListDecisionTarget | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useApplications(toApplicationQuery(state, tab))
  const { data: counts } = useApplicationCounts()
  const handleTab = (next: AdmissionsTab) => { setTab(next); setState((current) => ({ ...current, pageIndex: 0 })) }
  const tabLabel = ADMISSIONS_TABS.find((item) => item.key === tab)?.label ?? ''
  const closeDecision = useCallback(() => { setDeciding(null) }, [])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ApplicationRow>[]>(() => [
    {
      id: 'applicant',
      header: 'Applicant',
      accessorKey: 'applicant',
      cell: ({ row }) => (
        <Stack gap={0}>
          <Text weight="semibold">{row.original.applicant}</Text>
          <Text size="xs" tone="muted">{row.original.applicationNumber}</Text>
        </Stack>
      ),
    },
    { id: 'sponsor', header: 'Sponsor', accessorFn: (row) => row.sponsorName ?? '', enableSorting: false },
    { id: 'sponsorType', header: 'Sponsor Type', accessorFn: (row) => sponsorTypeLabel(row.sponsorType), enableSorting: false, cell: ({ row }) => <Badge tone={sponsorTypeTone(row.original.sponsorType)}>{sponsorTypeLabel(row.original.sponsorType)}</Badge> },
    { id: 'path', header: 'Path', accessorFn: (row) => pathLabel(row.path), enableSorting: false },
    { id: 'startYear', header: 'Start Year', accessorKey: 'startYear', enableSorting: false },
    {
      id: 'source',
      header: 'Source',
      accessorFn: (row) => sourceLabel(row.source),
      enableSorting: false,
      cell: ({ row }) => <Row gap={1}><Icon as={isSentFromSponsor(row.original.source) ? Send : FileText} /><Text>{sourceLabel(row.original.source)}</Text></Row>,
    },
    { id: 'receivedOn', header: 'Received Date', accessorKey: 'receivedOn', cell: ({ row }) => formatDate(row.original.receivedOn) },
    {
      id: 'missingCount',
      header: 'Missing Items',
      accessorKey: 'missingCount',
      enableSorting: false,
      meta: { align: 'center' },
      cell: ({ row }) => (row.original.missingCount > 0 ? <Badge tone="warning">{intToText(row.original.missingCount)}</Badge> : <Text tone="muted">0</Text>),
    },
    { id: 'status', header: 'Status', accessorFn: (row) => statusLabel(row.status), cell: ({ row }) => <Badge tone={statusTone(row.original.status)} dot>{statusLabel(row.original.status)}</Badge> },
    actionsColumn<ApplicationRow>((application) => [
      { key: 'review', id: 'menuItemReviewApplication', label: 'Review', icon: <Icon as={Eye} />, onSelect: () => { void navigate(ADMISSIONS_PATHS.review, { state: { id: application.id } }) } },
      {
        key: 'accept', id: 'menuItemAcceptApplication', label: 'Accept', icon: <Icon as={Check} />, disabled: application.status !== APPLICATION_STATUS.ready,
        disabledReason: application.status === APPLICATION_STATUS.accepted ? 'The Application Is Already Accepted.' : 'Accept Opens When Every Required Item Is Received Or Waived.', onSelect: () => { setDeciding({ id: application.id, kind: 'accept' }) },
      },
      {
        key: 'return', id: 'menuItemReturnApplication', label: 'Return', icon: <Icon as={Undo2} />, tone: 'danger', disabled: application.status === APPLICATION_STATUS.accepted || application.status === APPLICATION_STATUS.returned,
        disabledReason: 'The Application Is Already Accepted Or Returned.', onSelect: () => { setDeciding({ id: application.id, kind: 'return' }) },
      },
    ], (application) => application.applicant),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnAddApplication" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(ADMISSIONS_PATHS.add) }}>Add Application</Button>}
      />
      <PagePanel>
        <ButtonNavbar
          id="navAdmissions"
          ariaLabel="Choose Status"
          value={tab}
          onChange={handleTab}
          items={ADMISSIONS_TABS.map((item) => ({ key: item.key, id: `tab${item.label.replace(' ', '')}`, label: tabLabelWithCount(item.label, counts?.[TAB_COUNT[item.key]]), icon: ADMISSION_TAB_ICONS[item.label] }))}
        />
      </PagePanel>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblApplications"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="applications"
        onRowClick={(row) => { void navigate(ADMISSIONS_PATHS.review, { state: { id: row.id } }) }}
        emptyTitle={`No ${tab === 'all' ? '' : `${tabLabel} `}Applications`}
        emptyDescription="Applications sent by a sponsor arrive here; a paper application is added with Add Application."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ListDecisions target={deciding} onClose={closeDecision} />
    </Stack>
  )
  //#endregion
}
