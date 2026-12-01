import { useMemo } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { Eye, FilePen, PencilLine } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useMyEvaluations } from '../hooks/useMyPortal'
import type { MyEvaluationRow } from '../types/MyPortal.types'
import { LABEL_TONE, MY_PORTAL_PATHS } from '../utils/myPortalUtils'

const PAGE_TITLE = 'My Evaluations'

/** His evaluations with the status he reads: fill in the self-evaluation while it is due, read and sign a signed report, read a released one. */
export default function MyEvaluationsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data = [], isLoading, isFetching, error } = useMyEvaluations()
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MyEvaluationRow>[]>(() => [
    {
      id: 'cycle',
      header: 'Cycle',
      accessorKey: 'cycle',
      cell: ({ row }) => <Text weight="semibold">{row.original.cycle}{row.original.version > 1 ? ` · Version ${String(row.original.version)}` : ''}</Text>,
    },
    { id: 'label', header: 'Status', accessorKey: 'label', cell: ({ row }) => <Badge tone={LABEL_TONE[row.original.label]} dot>{row.original.label}</Badge> },
    { id: 'selfStatus', header: 'Self-Evaluation', accessorKey: 'selfStatus', cell: ({ row }) => <Badge tone={row.original.selfStatus === 'Pending' ? 'warning' : row.original.selfStatus === 'Submitted' ? 'success' : 'neutral'}>{row.original.selfStatus}</Badge> },
    { id: 'selfDue', header: 'Self-Evaluation Due', accessorFn: (row) => row.selfDue ?? '', cell: ({ row }) => formatDate(row.original.selfDue) || '-' },
    { id: 'releasedOn', header: 'Released On', accessorFn: (row) => row.releasedOn ?? '', cell: ({ row }) => formatDate(row.original.releasedOn) || '-' },
    actionsColumn<MyEvaluationRow>((row) => [
      ...(row.canSelfEvaluate || row.selfStatus === 'Submitted'
        ? [{ key: 'self', id: 'menuItemSelfEvaluation', label: row.canSelfEvaluate ? 'Self-Evaluation' : 'View Self-Evaluation', icon: <Icon as={PencilLine} />, onSelect: () => { void navigate(MY_PORTAL_PATHS.self, { state: { id: row.id } }) } }]
        : []),
      ...(row.canRead
        ? [{ key: 'read', id: 'menuItemReadReport', label: row.canSign ? 'Read And Sign' : 'View Report', icon: <Icon as={row.canSign ? FilePen : Eye} />, onSelect: () => { void navigate(MY_PORTAL_PATHS.report, { state: { id: row.id } }) } }]
        : []),
    ], (row) => row.cycle),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMyEvaluations"
        columns={columns}
        data={data}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchable={false}
        columnMenu={false}
        hidePrint
        emptyTitle="No Evaluations Yet"
        emptyDescription="Your evaluations appear here when a cycle opens."
      />
    </Stack>
  )
  //#endregion
}
