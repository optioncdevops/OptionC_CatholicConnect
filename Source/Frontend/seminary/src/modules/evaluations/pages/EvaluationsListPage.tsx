import { useCallback, useMemo, useState, type ReactNode } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { ArrowLeft, CalendarPlus, CheckCheck, ClipboardCheck, Eye, List, Lock, MessageSquareText, PencilLine, Send, ShieldCheck } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, Icon, Tooltip } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useAttemptLocked, useEvaluationList } from '../hooks/useEvaluations'
import type { EvaluationRow, EvaluationsTab } from '../types/Evaluations.types'
import { EVALUATIONS_PATHS, EVALUATIONS_TABS, SELF_TONE, STATUS_TONE, countOfTab, rowsOfTab } from '../utils/evaluationsUtils'
import { OpenCycleModal } from './partials/OpenCycleModal'

/** The icon at the end of each status button. */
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

const PAGE_TITLE = 'Evaluations'

/** Why a locked row has no action. */
const LOCKED = 'Excluded: Recorded As Spiritual Director'

/**
 * Evaluations: every evaluation the signed-in person may see, by status. The Admin sees all; a Formator his own seminarians and every one in Faculty
 * Review; Faculty only those in Faculty Review. A spiritual director sees his directee's row locked; opening it anyway is refused and logged.
 */
export default function EvaluationsListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, isFetching, error, refetch } = useEvaluationList()
  const { mutate: attemptLocked } = useAttemptLocked()
  //#endregion

  //#region States
  const [tab, setTab] = useState<EvaluationsTab>('All')
  const [opening, setOpening] = useState(false)
  //#endregion

  //#region Functions
  const all = useMemo(() => data?.rows ?? [], [data])
  const rows = useMemo(() => rowsOfTab(all, tab), [all, tab])
  //#endregion

  //#region Handlers
  const handleOpen = useCallback((row: EvaluationRow) => {
    if (row.locked) {
      attemptLocked(row.id, { onError: (e) => { notify.failure(PAGE_TITLE, e) } })
      return
    }
    void navigate(EVALUATIONS_PATHS.details, { state: { id: row.id } })
  }, [attemptLocked, navigate])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<EvaluationRow>[]>(() => [
    {
      id: 'seminarian',
      header: 'Seminarian',
      accessorKey: 'seminarian',
      cell: ({ row: { original: row } }) => (
        <Stack gap={0}>
          <Row gap={2}>
            <Text weight="semibold">{row.seminarian}</Text>
            <Show when={row.locked}><Badge tone="danger"><Icon as={Lock} size="xs" /> Excluded</Badge></Show>
            <Show when={row.version > 1}><Badge tone="info">Version {intToText(row.version)}</Badge></Show>
          </Row>
          <Text size="xs" tone="muted">{row.stage}</Text>
        </Stack>
      ),
    },
    { id: 'sponsor', header: 'Sponsor', accessorKey: 'sponsor' },
    { id: 'cycle', header: 'Cycle', accessorKey: 'cycle' },
    { id: 'formator', header: 'Formator', accessorKey: 'formator' },
    { id: 'selfEvaluation', header: 'Self-Evaluation', accessorKey: 'selfEvaluation', cell: ({ row }) => <Badge tone={SELF_TONE[row.original.selfEvaluation] ?? 'neutral'}>{row.original.selfEvaluation}</Badge> },
    { id: 'votes', header: 'Votes', accessorKey: 'votes', meta: { align: 'center' } },
    { id: 'status', header: 'Status', accessorKey: 'status', cell: ({ row }) => <Badge tone={STATUS_TONE[row.original.status]} dot>{row.original.status}</Badge> },
    {
      id: 'dueDate',
      header: 'Due Date',
      accessorKey: 'dueDate',
      cell: ({ row }) => <Text tone={row.original.overdue ? 'danger' : 'default'} weight={row.original.overdue ? 'semibold' : 'normal'}>{formatDate(row.original.dueDate)}</Text>,
    },
    { id: 'releasedOn', header: 'Released On', accessorFn: (row) => row.releasedOn ?? '', cell: ({ row }) => formatDate(row.original.releasedOn) || '-' },
    {
      id: 'acknowledged',
      header: 'Acknowledged By / On',
      accessorFn: (row) => row.acknowledgedBy ?? '',
      cell: ({ row: { original: row } }) => (row.acknowledgedBy ? <Stack gap={0}><Text size="xs">{row.acknowledgedBy}</Text><Text size="xs" tone="muted">{formatDate(row.acknowledgedOn)}</Text></Stack> : <Text tone="muted">-</Text>),
    },
    {
      id: 'reply',
      header: 'Reply',
      accessorFn: (row) => (row.hasReply ? 'Yes' : ''),
      meta: { align: 'center' },
      cell: ({ row }) => (row.original.hasReply ? <Tooltip content="The sponsor replied"><Button id={`btnReply${intToText(row.original.id)}`} variant="ghost" size="xs" startIcon={<Icon as={MessageSquareText} />}>Reply</Button></Tooltip> : null),
    },
    actionsColumn<EvaluationRow>((row) => [
      { key: 'open', id: 'menuItemOpenEvaluation', label: 'Open', icon: <Icon as={row.locked ? Lock : Eye} />, disabled: row.locked, disabledReason: LOCKED, onSelect: () => { handleOpen(row) } },
    ], (row) => row.seminarian),
  ], [handleOpen])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={data?.canOpenCycle ? <Button id="btnOpenCycle" startIcon={<Icon as={CalendarPlus} />} onClick={() => { setOpening(true) }}>Open Cycle</Button> : undefined}
      />
      <ButtonNavbar
        id="navEvaluations"
        ariaLabel="Choose Status"
        value={tab}
        onChange={setTab}
        items={EVALUATIONS_TABS.map((item) => ({ key: item, id: `tab${item.replace(' ', '')}`, label: <>{item}<Badge tone={item === 'All' ? 'neutral' : STATUS_TONE[item]}>{intToText(countOfTab(all, item))}</Badge></>, icon: EVALUATION_TAB_ICONS[item] }))}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data?.banner}>
        <Alert tone="warning" title="Evaluations Missing">{data?.banner}</Alert>
      </Show>
      <DataTable
        id="tblEvaluations"
        columns={columns}
        data={rows}
        getRowId={(row) => intToText(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="evaluations"
        onRowClick={handleOpen}
        emptyTitle="No Evaluations"
        emptyDescription="Open a cycle to create the evaluations of this year."
      />
      <OpenCycleModal open={opening} onClose={() => { setOpening(false) }} />
    </Stack>
  )
  //#endregion
}
