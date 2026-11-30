import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { Printer, Send } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useReleaseTranscript, useTranscripts } from '../../hooks/useAcademics'
import type { TranscriptRow } from '../../types/Academics.types'
import { ACADEMICS_PATHS } from '../../utils/academicsUtils'

const TITLE = 'Transcripts'

/** Transcripts (Admin): each seminarian's completed credits and the theology prerequisites; Print Transcript and Release Transcript To Sponsor. */
export function TranscriptsTab() {
  //#region Hooks
  const navigate = useNavigate()
  const { data = [], isLoading, isFetching, error, refetch } = useTranscripts(true)
  const release = useReleaseTranscript()
  //#endregion

  //#region States
  const [toRelease, setToRelease] = useState<TranscriptRow | null>(null)
  //#endregion

  //#region Handlers
  const handleRelease = () => {
    if (!toRelease) return
    release.mutate(toRelease.seminarianId, {
      onSuccess: (result) => { notify.result(TITLE, result); setToRelease(null) },
      onError: (e) => { notify.failure(TITLE, e); setToRelease(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<TranscriptRow>[]>(() => [
    {
      id: 'name',
      header: 'Seminarian',
      accessorKey: 'name',
      cell: ({ row }) => <Stack gap={0}><Text weight="semibold">{row.original.name}</Text><Text size="xs" tone="muted">{row.original.stage} · {row.original.yearLevel}</Text></Stack>,
    },
    { id: 'status', header: 'Status', accessorKey: 'status' },
    { id: 'credits', header: 'Credit Hours', accessorKey: 'credits', meta: { align: 'center' } },
    {
      id: 'prerequisites',
      header: 'Theology Prerequisites',
      accessorFn: (row) => (row.prerequisites.ok ? 'Met' : 'Not Met'),
      cell: ({ row: { original: { prerequisites } } }) => (
        <Row gap={1} wrap>
          <Badge tone={prerequisites.philosophy.ok ? 'success' : 'danger'}>Philosophy {intToText(prerequisites.philosophy.have)}/{intToText(prerequisites.philosophy.need)}</Badge>
          <Badge tone={prerequisites.theology.ok ? 'success' : 'danger'}>Theology {intToText(prerequisites.theology.have)}/{intToText(prerequisites.theology.need)}</Badge>
        </Row>
      ),
    },
    { id: 'lastRelease', header: 'Last Released', accessorFn: (row) => row.lastRelease ?? '', cell: ({ row }) => formatDate(row.original.lastRelease) || '-' },
    actionsColumn<TranscriptRow>((row) => [
      { key: 'print', id: 'menuItemPrintTranscript', label: 'Print Transcript', icon: <Icon as={Printer} />, onSelect: () => { void navigate(ACADEMICS_PATHS.transcript, { state: { seminarianId: row.seminarianId } }) } },
      { key: 'release', id: 'menuItemReleaseTranscript', label: 'Release Transcript To Sponsor', icon: <Icon as={Send} />, onSelect: () => { setToRelease(row) } },
    ], (row) => row.name),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblTranscripts"
        columns={columns}
        data={data}
        getRowId={(row) => String(row.seminarianId)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="transcripts"
        emptyTitle="No Seminarians"
      />
      <ConfirmDialog
        id="dlgReleaseTranscript"
        open={toRelease !== null}
        title="Release Transcript To Sponsor"
        message={`Release the transcript of ${toRelease?.name ?? 'this seminarian'} to his sponsor? Grades follow FERPA guidance; the release is written to the Audit Log.`}
        confirmLabel="Release"
        confirmIcon={<Icon as={Send} />}
        loading={release.isPending}
        onConfirm={handleRelease}
        onCancel={() => { setToRelease(null) }}
      />
    </Stack>
  )
  //#endregion
}
