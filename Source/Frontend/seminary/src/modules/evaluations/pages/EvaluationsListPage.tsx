import { useCallback, useMemo, useState, type ReactNode } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { ArrowLeft, CalendarPlus, CheckCheck, ClipboardCheck, Eye, List, Lock, MessageSquareText, PencilLine, Send, ShieldCheck } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, Icon, Tooltip } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useEvaluationList, useEvaluationLookups } from '../hooks/useEvaluations'
import type { EvaluationRow, EvaluationsTab } from '../types/Evaluations.types'
import { EVALUATIONS_PATHS, EVALUATIONS_TABS, SELF_LABEL, SELF_TONE, STATUS_LABEL, STATUS_TONE, toEvaluationQuery, versionText } from '../utils/evaluationsUtils'

const PAGE_TITLE = 'Evaluations'

const EVALUATION_TAB_ICONS: Record<string, ReactNode> = {
  All: <Icon as={List} />,
  Draft: <Icon as={PencilLine} />,
  'Faculty Review': <Icon as={ClipboardCheck} />,
  'Sent Back': <Icon as={ArrowLeft} />,
  'Admin Signed': <Icon as={ShieldCheck} />,
  'Seminarian Read': <Icon as={Eye} />,
  Released: <Icon as={Send} />,
  Acknowledged: <Icon as={CheckCheck} />,
}

/** Why a locked row has no action. */
const LOCKED = 'Excluded: Recorded As Spiritual Director'

/**
 * Evaluations: every evaluation the signed-in person may see, by status, paged on the server. The Admin sees all; a Formator his own seminarians and every
 * one in Faculty Review; Faculty only those in Faculty Review. A spiritual director sees his directee's row locked; opening it anyway is refused and logged by the API.
 */
export default function EvaluationsListPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [tab, setTab] = useState<EvaluationsTab>('All')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const status = EVALUATIONS_TABS.find((item) => item.tab === tab)?.status
  const { data, isLoading, isFetching, error, refetch } = useEvaluationList(toEvaluationQuery(state, status))
  const { data: lookups } = useEvaluationLookups()
  const missing = lookups?.missing ?? []
  //#endregion

  //#region Handlers
  const handleOpen = useCallback((row: EvaluationRow) => { void navigate(EVALUATIONS_PATHS.details, { state: { id: row.id } }) }, [navigate])
  const handleTab = (next: EvaluationsTab) => { setTab(next); setState({ ...state, pageIndex: 0 }) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<EvaluationRow>[]>(() => [
    {
      id: 'seminarian',
      header: 'Seminarian',
      accessorKey: 'seminarianName',
      cell: ({ row: { original: row } }) => (
        <Stack gap={0}>
          <Row gap={2}>
            <Text weight="semibold">{row.seminarianName}</Text>
            <Show when={row.locked}><Badge tone="danger"><Icon as={Lock} size="xs" /> Excluded</Badge></Show>
            <Show when={row.versionNumber > 1}><Badge tone="info">{versionText(row.versionNumber)}</Badge></Show>
          </Row>
          <Text size="xs" tone="muted">{row.stageName}</Text>
        </Stack>
      ),
    },
    { id: 'sponsor', header: 'Sponsor', accessorFn: (row) => row.sponsorName ?? '', enableSorting: false },
    { id: 'cycle', header: 'Cycle', accessorKey: 'cycleName', enableSorting: false },
    { id: 'formator', header: 'Formator', accessorFn: (row) => row.formatorName ?? '', enableSorting: false },
    {
      id: 'selfEvaluation',
      header: 'Self-Evaluation',
      accessorFn: (row) => SELF_LABEL[row.selfEvaluationStatus] ?? '',
      enableSorting: false,
      cell: ({ row }) => <Badge tone={SELF_TONE[row.original.selfEvaluationStatus] ?? 'neutral'}>{SELF_LABEL[row.original.selfEvaluationStatus]}</Badge>,
    },
    { id: 'votes', header: 'Votes', accessorFn: (row) => `${intToText(row.votesCount)} / ${intToText(row.votersTotal)}`, enableSorting: false, meta: { align: 'center' } },
    { id: 'status', header: 'Status', accessorFn: (row) => STATUS_LABEL[row.status], cell: ({ row }) => <Badge tone={STATUS_TONE[row.original.status]} dot>{STATUS_LABEL[row.original.status]}</Badge> },
    {
      id: 'dueDate',
      header: 'Due Date',
      accessorFn: (row) => row.dueDate ?? '',
      cell: ({ row }) => <Text tone={row.original.overdue ? 'danger' : 'default'} weight={row.original.overdue ? 'semibold' : 'normal'}>{formatDate(row.original.dueDate)}</Text>,
    },
    { id: 'releasedOn', header: 'Released On', accessorFn: (row) => row.releasedAt ?? '', enableSorting: false, cell: ({ row }) => formatDate(row.original.releasedAt) || '-' },
    {
      id: 'acknowledged',
      header: 'Acknowledged By / On',
      accessorFn: (row) => row.acknowledgedByName ?? '',
      enableSorting: false,
      cell: ({ row: { original: row } }) => (row.acknowledgedByName ? <Stack gap={0}><Text size="xs">{row.acknowledgedByName}</Text><Text size="xs" tone="muted">{formatDate(row.acknowledgedAt)}</Text></Stack> : <Text tone="muted">-</Text>),
    },
    {
      id: 'reply',
      header: 'Reply',
      accessorFn: (row) => (row.hasReply ? 'Yes' : ''),
      enableSorting: false,
      meta: { align: 'center' },
      cell: ({ row }) => (row.original.hasReply ? <Tooltip content="The sponsor replied"><Button id={`btnReply${intToText(row.original.id)}`} variant="ghost" size="xs" startIcon={<Icon as={MessageSquareText} />}>Reply</Button></Tooltip> : null),
    },
    actionsColumn<EvaluationRow>((row) => [
      { key: 'open', id: 'menuItemOpenEvaluation', label: 'Open', icon: <Icon as={row.locked ? Lock : Eye} />, disabled: row.locked, disabledReason: LOCKED, onSelect: () => { handleOpen(row) } },
    ], (row) => row.seminarianName),
  ], [handleOpen])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={lookups?.caller.canDecide ? <Button id="btnOpenCycle" startIcon={<Icon as={CalendarPlus} />} onClick={() => { void navigate(EVALUATIONS_PATHS.openCycle) }}>Open Cycle</Button> : undefined}
      />
      <PagePanel>
        <ButtonNavbar
          id="navEvaluations"
          ariaLabel="Choose Status"
          value={tab}
          onChange={handleTab}
          items={EVALUATIONS_TABS.map((item) => ({ key: item.tab, id: `tab${item.tab.replace(' ', '')}`, label: item.tab, icon: EVALUATION_TAB_ICONS[item.tab] }))}
        />
        <Show when={missing.length > 0}>
          <Alert tone="warning" title="Evaluations Missing">{missing.map((person) => person.name).join(', ')}</Alert>
        </Show>
      </PagePanel>
      <DataTable
        id="tblEvaluations"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => intToText(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportFileName="evaluations"
        onRowClick={handleOpen}
        emptyTitle="No Evaluations"
        emptyDescription="Open a cycle to create the evaluations of this year."
      />
    </Stack>
  )
  //#endregion
}
