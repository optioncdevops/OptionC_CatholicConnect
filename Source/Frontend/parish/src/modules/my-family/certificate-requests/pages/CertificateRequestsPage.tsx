import { useMemo, useState } from 'react'
import { Ban, Download, History, Pencil, Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useCancelCertificateRequest, useCertificateRequestList, useIssueCertificateTicket } from '../hooks/useCertificateRequests'
import type { CertificateItemRow } from '../types/CertificateRequest.types'
import { CERTIFICATE_STATUS_FILTERS, certificateStatusLabel, certificateStatusTone, toCertificateRequestQuery } from '../utils/certificateRequestUtils'
import { CertificateHistoryDialog } from './partials/CertificateHistoryDialog'
import { NewCertificateRequestDialog } from './partials/NewCertificateRequestDialog'
import { ResubmitCertificateDialog } from './partials/ResubmitCertificateDialog'

const PAGE_TITLE = 'Certificate Requests'

/**
 * Certificate Requests (`/certificate-requests`, menu "My Family", feature 304, phase 16 step C): the certificates of the member's requests, paged, searched and
 * sorted on the server, with a status filter. New Request asks for Baptism, First Holy Communion, Confirmation and Matrimony certificates of the members the
 * member may see (decision F4); each goes to the parish that holds the register entry. A pending certificate can be cancelled; one the parish returned for correction is corrected and resubmitted, or cancelled (script 859). An approved one opens ONCE in the
 * certificate viewer (decision F9): View Certificate asks the API for a single-use ticket and opens the viewer; afterwards the row reads "Already Downloaded"
 * until the parish reissues it.
 */
export default function CertificateRequestsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/certificate-requests')
  const cancel = useCancelCertificateRequest()
  const ticket = useIssueCertificateTicket()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [statusFilter, setStatusFilter] = useState('')
  const [newOpen, setNewOpen] = useState(false)
  const [toCancel, setToCancel] = useState<CertificateItemRow | null>(null)
  const [toResubmit, setToResubmit] = useState<CertificateItemRow | null>(null)
  const [toView, setToView] = useState<CertificateItemRow | null>(null)
  const [historyOf, setHistoryOf] = useState<CertificateItemRow | null>(null)
  const { data, isLoading, isFetching, error } = useCertificateRequestList(toCertificateRequestQuery(state, statusFilter))
  //#endregion

  //#region Handlers
  const selectStatus = (value: string | null) => {
    setStatusFilter(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmCancel = () => {
    if (!toCancel) return
    cancel.mutate({ itemId: toCancel.id }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToCancel(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToCancel(null) },
    })
  }

  const confirmView = () => {
    if (!toView) return
    ticket.mutate({ itemId: toView.id }, {
      onSuccess: (result) => {
        setToView(null)
        if (result.data) void navigate('/certificate-view', { state: { kind: result.data.kind, ticket: result.data.ticketId, template: result.data.templateCode, backTo: '/certificate-requests' } })
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToView(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CertificateItemRow>[]>(() => [
    { id: 'code', header: 'Request Ref', accessorKey: 'code' },
    { id: 'requestedAt', header: 'Requested On', accessorFn: (row) => formatUtcDateTime(row.requestedAt) },
    { id: 'memberName', header: 'Member', accessorFn: (row) => row.memberName ?? '-' },
    { id: 'kindName', header: 'Certificate', accessorKey: 'kindName' },
    { id: 'issuingParishName', header: 'Issuing Parish', accessorKey: 'issuingParishName' },
    { id: 'purpose', header: 'Purpose', accessorKey: 'purpose', enableSorting: false },
    { id: 'statusName', header: 'Status', accessorFn: (row) => certificateStatusLabel(row.status), cell: ({ row }) => <Badge tone={certificateStatusTone(row.original.status)} dot>{certificateStatusLabel(row.original.status)}</Badge> },
    { id: 'decisionNote', header: 'Parish Note', accessorFn: (row) => row.decisionNote ?? '-', enableSorting: false },
    actionsColumn<CertificateItemRow>((row) => [
      ...(access.canWrite && row.status === 2 ? [{ key: 'view', id: 'menuItemViewCertificate', label: 'View Certificate', icon: <Icon as={Download} />, onSelect: () => { setToView(row) } }] : []),
      ...(access.canWrite && row.status === 6 ? [{ key: 'resubmit', id: 'menuItemResubmitCertificate', label: 'Correct And Resubmit', icon: <Icon as={Pencil} />, onSelect: () => { setToResubmit(row) } }] : []),
      ...(access.canWrite && (row.status === 1 || row.status === 6) ? [{ key: 'cancel', id: 'menuItemCancelCertificateRequest', label: 'Cancel Request', icon: <Icon as={Ban} />, tone: 'danger' as const, onSelect: () => { setToCancel(row) } }] : []),
      { key: 'history', id: 'menuItemCertificateHistory', label: 'History', icon: <Icon as={History} />, onSelect: () => { setHistoryOf(row) } },
    ]),
  ], [access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description="Ask your parish for sacrament certificates and view an approved certificate once."
        actions={
          <Show when={access.canWrite}>
            <Button id="btnNewCertificateRequest" startIcon={<Icon as={Plus} />} onClick={() => { setNewOpen(true) }}>New Request</Button>
          </Show>
        }
      />
      <FilterBar>
        <Select id="filterCertificateStatus" label="Filter By Status" placeholder="All statuses" value={statusFilter} options={CERTIFICATE_STATUS_FILTERS} onChange={selectStatus} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblCertificateRequests"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="certificate-requests"
        emptyTitle="No Certificate Requests"
        emptyDescription={access.canWrite ? 'Ask for a certificate with New Request.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState, allowAll: true }}
      />
      <NewCertificateRequestDialog open={newOpen} pageTitle={PAGE_TITLE} onClose={() => { setNewOpen(false) }} />
      <CertificateHistoryDialog item={historyOf} pageTitle={PAGE_TITLE} onClose={() => { setHistoryOf(null) }} />
      <ResubmitCertificateDialog item={toResubmit} pageTitle={PAGE_TITLE} onClose={() => { setToResubmit(null) }} />
      <ConfirmDialog
        id="dlgCancelCertificateRequest"
        open={toCancel !== null}
        title="Cancel Request"
        message={toCancel ? `The ${toCancel.kindName} certificate request for ${toCancel.memberName ?? '-'} will be canceled.` : ''}
        confirmLabel="Cancel Request"
        tone="danger"
        loading={cancel.isPending}
        onConfirm={confirmCancel}
        onCancel={() => { setToCancel(null) }}
      />
      <ConfirmDialog
        id="dlgViewCertificate"
        open={toView !== null}
        title="View Certificate"
        message={toView ? `The ${toView.kindName} certificate of ${toView.memberName ?? '-'} can be viewed only once. Print or download it while it is open; afterwards it shows as already downloaded.` : ''}
        confirmLabel="View Certificate"
        tone="primary"
        loading={ticket.isPending}
        onConfirm={confirmView}
        onCancel={() => { setToView(null) }}
      />
    </Stack>
  )
  //#endregion
}
