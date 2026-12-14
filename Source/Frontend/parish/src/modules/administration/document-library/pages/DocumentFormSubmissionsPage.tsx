import { useMemo, useState } from 'react'
import { Eye, FileSpreadsheet } from '@app/components/icons/fontAwesome'
import { useLocation } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, EmptyState, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useExportFormSubmissions, useFormSubmissions, useLibraryDocuments } from '../hooks/useDocumentLibrary'
import type { FormSubmissionRow } from '../types/DocumentLibrary.types'
import {
  SUBMISSION_STATUS_OPTIONS, documentIdText, isNewSubmission, submissionFamilyText, submissionStatusName, submissionsFileName, toFormSubmissionQuery, toOnlineFormDocumentQuery,
} from '../utils/documentLibraryUtils'
import { FormSubmissionModal } from './partials/FormSubmissionModal'

const PAGE_TITLE = 'Form Submissions'

/**
 * Form Submissions (`/document-form-submissions`): the submissions of one Online Form document, chosen in the Form select (preset from `location.state` when the
 * library list opens it; the bell notification of a new submission links here without one). Paged, sorted (Submitted At, User, Family, Status) and searched on the
 * server, with a Status filter; View opens the answers with Mark As Reviewed; Export To Excel saves the grid's filters as an `.xlsx` file. Only the Parish Admin and
 * the Pastor reach it (the API answers 403 with its message for any other role).
 */
export default function DocumentFormSubmissionsPage() {
  //#region Hooks
  const { state: locationState } = useLocation()
  const access = useFeatureAccess('/document-library')
  const exporter = useExportFormSubmissions()
  //#endregion

  //#region States
  const [documentText, setDocumentText] = useState(() => documentIdText(locationState))
  const [formSearch, setFormSearch] = useState('')
  const [status, setStatus] = useState('')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [viewingId, setViewingId] = useState<number>()
  const debouncedFormSearch = useDebounce(formSearch, appConfig.searchDebounceMs)
  const forms = useLibraryDocuments(toOnlineFormDocumentQuery(debouncedFormSearch))
  const documentId = toPositiveInt(documentText)
  const query = toFormSubmissionQuery(documentId ?? 0, status, state)
  const { data, isLoading, isFetching, error } = useFormSubmissions(query, documentId !== undefined)
  //#endregion

  //#region Functions
  const formOptions = useMemo(() => (forms.data?.items ?? []).map((form) => ({ value: idToText(form.id), label: form.title })), [forms.data])
  const formTitle = formOptions.find((option) => option.value === documentText)?.label ?? ''
  //#endregion

  //#region Handlers
  const changeForm = (value: string | null) => {
    setDocumentText(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const changeStatus = (value: string | null) => {
    setStatus(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const exportSubmissions = () => {
    exporter.mutate(query, {
      onSuccess: (file) => { saveFile(file, submissionsFileName(formTitle)) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FormSubmissionRow>[]>(() => [
    { id: 'userName', header: 'User', accessorKey: 'userName' },
    { id: 'familyName', header: 'Family', accessorFn: (row) => submissionFamilyText(row.familyName, row.familyCode) },
    { id: 'submittedAt', header: 'Submitted At', accessorFn: (row) => formatUtcDateTime(row.submittedAt) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => submissionStatusName(row.status),
      cell: ({ row }) => <Badge tone={isNewSubmission(row.original.status) ? 'warning' : 'success'}>{submissionStatusName(row.original.status)}</Badge>,
    },
    actionsColumn<FormSubmissionRow>((row) => [
      { key: 'view', id: 'menuItemViewSubmission', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewingId(row.id) } },
    ]),
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Button id="btnExportSubmissions" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} disabled={documentId === undefined || (data?.totalCount ?? 0) === 0} loading={exporter.isPending} onClick={exportSubmissions}>
            Export To Excel
          </Button>
        }
      />
      <Show when={error ?? forms.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? forms.error)}</Alert>
      </Show>
      <FilterBar fill>
        <Select
          id="ddlFormDocument"
          label="Form"
          placeholder="Select form"
          value={documentText}
          onChange={changeForm}
          onSearch={setFormSearch}
          options={formOptions}
          clearable={false}
        />
        <Select id="filterSubmissionStatus" label="Status" placeholder="All" value={status} onChange={changeStatus} options={SUBMISSION_STATUS_OPTIONS} searchable={false} />
      </FilterBar>
      <Show when={documentId !== undefined} fallback={<EmptyState title="Choose A Form" description="Choose an online form to see its submissions." />}>
        <DataTable
          id="tblFormSubmissions"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          onRowClick={(row) => { setViewingId(row.id) }}
          loading={isLoading || isFetching}
          columnMenu={false}
          hidePrint
          emptyTitle="No Submissions Found"
          emptyDescription="Nobody has submitted this form yet, or none matches the search or the filter."
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Show>
      {viewingId !== undefined && <FormSubmissionModal submissionId={viewingId} canWrite={access.canWrite} pageTitle={PAGE_TITLE} onClose={() => { setViewingId(undefined) }} />}
    </Stack>
  )
  //#endregion
}
