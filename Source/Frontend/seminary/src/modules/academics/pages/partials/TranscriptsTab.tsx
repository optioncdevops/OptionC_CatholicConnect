import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { FileText, Send } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useReleaseTranscript, useTranscripts } from '../../hooks/useAcademics'
import type { TranscriptRow } from '../../types/Academics.types'
import { ACADEMICS_PATHS, creditsText, seminarianStatusLabel, toPageQuery } from '../../utils/academicsUtils'

const TITLE = 'Transcripts'

/** Transcripts (Admin): each seminarian's completed credits and the theology prerequisites (paged on the server); View Transcript and Release Transcript To Sponsor. */
export function TranscriptsTab() {
  //#region Hooks
  const navigate = useNavigate()
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error, refetch } = useTranscripts(toPageQuery(state))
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
      id: 'Name',
      header: 'Seminarian',
      accessorKey: 'name',
      cell: ({ row }) => <Stack gap={0}><Text weight="semibold">{row.original.name}</Text><Text size="xs" tone="muted">{[row.original.stageName, row.original.yearLevel].filter(Boolean).join(' · ')}</Text></Stack>,
    },
    { id: 'status', header: 'Status', accessorFn: (row) => seminarianStatusLabel(row.status), enableSorting: false },
    { id: 'Credits', header: 'Credit Hours', accessorFn: (row) => creditsText(row.totalCredits), meta: { align: 'center' } },
    {
      id: 'prerequisites',
      header: 'Theology Prerequisites',
      enableSorting: false,
      accessorFn: (row) => (row.prerequisitesMet ? 'Met' : 'Not Met'),
      cell: ({ row: { original } }) => (
        <Row gap={1} wrap>
          <Badge tone={original.prerequisitesMet ? 'success' : 'danger'}>{original.prerequisitesMet ? 'Met' : 'Not Met'}</Badge>
          <Badge tone="neutral">Philosophy {creditsText(original.philosophyCredits)}</Badge>
          <Badge tone="neutral">Theology {creditsText(original.theologyCredits)}</Badge>
        </Row>
      ),
    },
    { id: 'LastRelease', header: 'Last Released', accessorFn: (row) => row.lastReleasedAt ?? '', cell: ({ row }) => formatDate(row.original.lastReleasedAt) || '-' },
    actionsColumn<TranscriptRow>((row) => [
      { key: 'view', id: 'menuItemViewTranscript', label: 'View Transcript', icon: <Icon as={FileText} />, onSelect: () => { void navigate(ACADEMICS_PATHS.transcript, { state: { seminarianId: row.seminarianId } }) } },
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
        data={data?.items ?? []}
        getRowId={(row) => String(row.seminarianId)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="transcripts"
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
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
