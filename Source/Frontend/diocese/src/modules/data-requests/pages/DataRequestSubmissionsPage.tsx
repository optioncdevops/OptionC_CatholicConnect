import { useCallback, useMemo, useState } from 'react'
import { Archive, ArrowLeft, Check, Download, Pencil, RotateCcw, Undo2, X } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { RadioGroup, toDropdownOptions } from '@app/components/formControls'
import { Fact, FilterBar, Grid, PageHeader, Row, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { downloadBlob } from '@app/utilities/downloadFile'
import { useCompleteDataRequest, useDownloadSubmissionFile, useSaveDisposition, useSubmissions } from '../hooks/useDataRequests'
import type { DispositionTarget, SubmissionFilter, SubmissionRow } from '../types/DataRequest.types'
import { DATA_REQUEST_PATHS, DATA_REQUEST_TITLE, SUBMISSION_STATUS_TONE, acceptedText, filterSubmissions, requestIdFromState, toDispositionInput, toSubmissionFilter } from '../utils/dataRequestUtils'
import { DISPOSITION_TYPES, SUBMISSION_FILTERS } from '../validators/DataRequest.validator'
import { DispositionModal } from './partials/DispositionModal'

/**
 * The submissions of one data request (legacy `/submissions`; the request id in `location.state`): the request, its progress and the latest
 * submission of each school, filtered in the browser (the legacy API sends one row per school, not paged: client-mode table). A file answer
 * downloads; a writer accepts or rejects a pending submission (with a comment), sets a decided one back to pending, and completes and archives
 * the request or reverses its archive.
 */
export default function DataRequestSubmissionsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const requestId = requestIdFromState(useLocation().state)
  const access = useFeatureAccess(DATA_REQUEST_PATHS.list)
  const { data, isLoading, isFetching, error } = useSubmissions(requestId)
  const { mutate: downloadFile, isPending: isDownloading } = useDownloadSubmissionFile()
  const disposition = useSaveDisposition()
  const complete = useCompleteDataRequest()
  //#endregion

  //#region States
  const [filter, setFilter] = useState<SubmissionFilter>('all')
  const [target, setTarget] = useState<DispositionTarget | null>(null)
  const [toUndo, setToUndo] = useState<SubmissionRow | null>(null)
  const [confirmArchive, setConfirmArchive] = useState(false)
  //#endregion

  //#region Functions
  const isComplete = data?.isComplete ?? false
  const canDecide = access.canWrite && !isComplete
  const rows = useMemo(() => filterSubmissions(data?.rows ?? [], filter), [data?.rows, filter])
  const backToList = () => { void navigate(DATA_REQUEST_PATHS.list, { state: { tab: isComplete ? 'archive' : 'requests' } }) }
  //#endregion

  //#region Handlers
  const handleDownload = useCallback((row: SubmissionRow) => {
    if (row.submissionId === undefined) return
    downloadFile(row.submissionId, {
      onSuccess: (file) => { downloadBlob(file, row.fileName) },
      onError: (e) => { notify.failure(DATA_REQUEST_TITLE, e) },
    })
  }, [downloadFile])

  const handleConfirmUndo = () => {
    if (toUndo?.submissionId === undefined) return
    disposition.mutate(toDispositionInput(toUndo.submissionId, DISPOSITION_TYPES.pending, { comment: '' }), {
      onSuccess: (result) => { notify.result(DATA_REQUEST_TITLE, result); setToUndo(null) },
      onError: (e) => { notify.failure(DATA_REQUEST_TITLE, e); setToUndo(null) },
    })
  }

  const handleConfirmArchive = () => {
    if (!data) return
    complete.mutate({ requestId: data.requestId, isComplete: !data.isComplete }, {
      onSuccess: (result) => { notify.result(DATA_REQUEST_TITLE, result); setConfirmArchive(false) },
      onError: (e) => { notify.failure(DATA_REQUEST_TITLE, e); setConfirmArchive(false) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SubmissionRow>[]>(() => [
    { id: 'schoolName', header: 'School Name', accessorKey: 'schoolName' },
    { id: 'submittedDate', header: 'Date Submitted', accessorKey: 'submittedDate', cell: ({ row }) => formatDate(row.original.submittedDate) },
    { id: 'answer', header: 'Latest Submission', accessorFn: (row) => row.fileName || row.answer, enableSorting: false },
    { id: 'status', header: 'Status', accessorKey: 'statusName', cell: ({ row }) => <Badge tone={SUBMISSION_STATUS_TONE[row.original.status]}>{row.original.statusName}</Badge> },
    { id: 'comment', header: 'Comment', accessorKey: 'comment', enableSorting: false },
    { id: 'dispositionedDate', header: 'Reviewed', accessorKey: 'dispositionedDate', cell: ({ row }) => formatDate(row.original.dispositionedDate) },
    actionsColumn<SubmissionRow>((row) => {
      const submissionId = row.submissionId
      if (submissionId === undefined) return []
      return [
        ...(row.fileName !== ''
          ? [{ key: 'download', id: 'menuItemDownloadSubmission', label: 'Download File', icon: <Icon as={Download} />, onSelect: () => { handleDownload(row) } }]
          : []),
        ...(canDecide && row.status === 'pending'
          ? [
              { key: 'accept', id: 'menuItemAcceptSubmission', label: 'Accept', icon: <Icon as={Check} />, onSelect: () => { setTarget({ submissionId, schoolName: row.schoolName, dispositionTypeId: DISPOSITION_TYPES.accepted }) } },
              { key: 'reject', id: 'menuItemRejectSubmission', label: 'Reject', icon: <Icon as={X} />, tone: 'danger' as const, onSelect: () => { setTarget({ submissionId, schoolName: row.schoolName, dispositionTypeId: DISPOSITION_TYPES.rejected }) } },
            ]
          : []),
        ...(canDecide && (row.status === 'accepted' || row.status === 'rejected')
          ? [{ key: 'undo', id: 'menuItemUndoSubmission', label: 'Set Back To Pending', icon: <Icon as={Undo2} />, onSelect: () => { setToUndo(row) } }]
          : []),
      ]
    }),
  ], [canDecide, handleDownload])
  //#endregion

  //#region Render
  if (requestId === undefined) return <Navigate to={DATA_REQUEST_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  if (error) return <Alert tone="danger" title={DATA_REQUEST_TITLE}>{errorMessage(error)}</Alert>
  const back = <Button id="btnBackToDataRequests" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={backToList}>Back</Button>
  if (!data) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={DATA_REQUEST_TITLE} actions={back} />
        <EmptyState title="Data Request Not Found" description="This data request is not one of the diocese's data requests." />
      </Stack>
    )
  }

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={DATA_REQUEST_TITLE}
        actions={(
          <Row gap={2}>
            {back}
            <Show when={access.canWrite && !isComplete}>
              <Button id="btnEditDataRequest" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(DATA_REQUEST_PATHS.edit, { state: { id: data.requestId } }) }}>Edit Request</Button>
            </Show>
            <Show when={access.canWrite}>
              <Button id="btnArchiveDataRequest" startIcon={<Icon as={isComplete ? RotateCcw : Archive} />} onClick={() => { setConfirmArchive(true) }}>{isComplete ? 'Reverse Archive' : 'Complete And Archive'}</Button>
            </Show>
          </Row>
        )}
      />
      <PrimaryCard id="cardDataRequest" title={data.requestName} actions={isComplete ? <Badge tone="neutral">Archived</Badge> : <Badge tone="success">Active</Badge>}>
        <Stack gap={4}>
          <Grid cols={3}>
            <Fact id="txtDataRequestType" label="Type Of Data Requested" value={data.typeName} />
            <Fact id="txtDataRequestDueDate" label="Due Date" value={formatDate(data.dueDate)} />
            <Fact id="txtDataRequestSchools" label="Schools" value={String(data.totalSchools)} />
          </Grid>
          <Fact id="txtDataRequestDescription" label="Description" value={data.description} multiline />
        </Stack>
      </PrimaryCard>
      <Grid cols={2}>
        <StatCard label="Schools With A Submission" value={acceptedText({ accepted: data.schoolsWithSubmission, total: data.totalSchools })} icon={<Icon as={Download} size="lg" />} tone="info" />
        <StatCard label="Schools With An Accepted Submission" value={acceptedText({ accepted: data.acceptedSchools, total: data.totalSchools })} icon={<Icon as={Check} size="lg" />} />
      </Grid>
      <FilterBar>
        <RadioGroup name="filterSubmissionStatus" label="Submission Status" hideLabel direction="horizontal" options={toDropdownOptions(SUBMISSION_FILTERS)} value={filter} onValueChange={(value) => { setFilter(toSubmissionFilter(value)) }} />
      </FilterBar>
      <DataTable
        id="tblSubmissions"
        columns={columns}
        data={rows}
        getRowId={(row) => String(row.schoolId)}
        loading={isFetching || isDownloading}
        searchPlaceholder="Search by school..."
        exportFileName="data-request-submissions"
        emptyTitle="No Schools Found"
        emptyDescription="No school matches this filter."
      />
      <DispositionModal target={target} onClose={() => { setTarget(null) }} />
      <ConfirmDialog
        id="dlgUndoSubmission"
        open={toUndo !== null}
        title="Set Back To Pending"
        message={`Are you sure you want to undo the review of ${toUndo?.schoolName ?? 'this school'} and set it back to pending?`}
        confirmLabel="Set Back To Pending"
        confirmIcon={<Icon as={Undo2} />}
        loading={disposition.isPending}
        onConfirm={handleConfirmUndo}
        onCancel={() => { setToUndo(null) }}
      />
      <ConfirmDialog
        id="dlgArchiveDataRequest"
        open={confirmArchive}
        title={isComplete ? 'Reverse Archive' : 'Complete And Archive'}
        message={isComplete
          ? 'Reversing the archive will again require schools to fulfill this data request. Are you sure?'
          : 'Are you sure you want to complete and archive this data request? Schools will no longer be able to make submissions.'}
        confirmLabel={isComplete ? 'Reverse Archive' : 'Complete And Archive'}
        confirmIcon={<Icon as={isComplete ? RotateCcw : Archive} />}
        loading={complete.isPending}
        onConfirm={handleConfirmArchive}
        onCancel={() => { setConfirmArchive(false) }}
      />
    </Stack>
  )
  //#endregion
}
