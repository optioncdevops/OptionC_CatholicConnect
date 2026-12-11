import { useMemo, useState } from 'react'
import { Check, History, RotateCcw, Undo2, XCircle } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useCertificateApprovalList } from '../hooks/useCertificateApprovals'
import type { CertificateApprovalRow, CertificateDecision } from '../types/CertificateApproval.types'
import {
  CERTIFICATE_APPROVAL_STATUS_FILTERS, CERTIFICATE_REISSUE_ROLES, certificateApprovalStatusLabel, certificateApprovalStatusTone, toCertificateApprovalQuery,
} from '../utils/certificateApprovalUtils'
import { CertificateDecisionDialog } from './partials/CertificateDecisionDialog'
import { CertificateHistoryDialog } from './partials/CertificateHistoryDialog'

const PAGE_TITLE = 'Certificate Approvals'

/**
 * Certificate Approvals (`/certificate-approvals`, feature 305, phase 16 step C): the certificates whose register entry is in the signed-in user's parish
 * (decision G10: a request that spans parishes is decided item by item, each by its own parish), paged, searched and sorted on the server, with a status
 * filter. With Read/Write a pending certificate is approved (optional note), returned for correction or rejected (reason required; script 859 added the return); an Admin or the Pastor reissues a viewed one with a
 * reason (decision F10). Every change notifies the requester; the API checks the status and the role again.
 */
export default function CertificateApprovalsPage() {
  //#region Hooks
  const access = useFeatureAccess('/certificate-approvals')
  const roleId = useSession((state) => state.user?.roleId)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [statusFilter, setStatusFilter] = useState('1')
  const [target, setTarget] = useState<{ item: CertificateApprovalRow; decision: CertificateDecision } | null>(null)
  const [historyOf, setHistoryOf] = useState<CertificateApprovalRow | null>(null)
  const { data, isLoading, isFetching, error } = useCertificateApprovalList(toCertificateApprovalQuery(state, statusFilter))
  const canReissue = access.canWrite && roleId !== undefined && CERTIFICATE_REISSUE_ROLES.includes(roleId)
  //#endregion

  //#region Handlers
  const selectStatus = (value: string | null) => {
    setStatusFilter(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CertificateApprovalRow>[]>(() => [
    { id: 'code', header: 'Request Ref', accessorKey: 'code' },
    { id: 'requestedAt', header: 'Requested On', accessorFn: (row) => formatUtcDateTime(row.requestedAt) },
    { id: 'requesterName', header: 'Requested By', accessorFn: (row) => row.requesterName ?? '-' },
    { id: 'memberName', header: 'Member', accessorFn: (row) => row.memberName ?? '-' },
    { id: 'kindName', header: 'Certificate', accessorKey: 'kindName' },
    { id: 'entryCode', header: 'Register Ref', accessorFn: (row) => row.entryCode ?? '-', enableSorting: false },
    { id: 'purpose', header: 'Purpose', accessorKey: 'purpose', enableSorting: false },
    { id: 'statusName', header: 'Status', accessorFn: (row) => certificateApprovalStatusLabel(row.status), cell: ({ row }) => <Badge tone={certificateApprovalStatusTone(row.original.status)} dot>{certificateApprovalStatusLabel(row.original.status)}</Badge> },
    { id: 'viewedAt', header: 'Viewed On', accessorFn: (row) => formatUtcDateTime(row.viewedAt), enableSorting: false },
    actionsColumn<CertificateApprovalRow>((row) => [
      ...(access.canWrite && row.status === 1
        ? [
            { key: 'approve', id: 'menuItemApproveCertificate', label: 'Approve', icon: <Icon as={Check} />, onSelect: () => { setTarget({ item: row, decision: 'approve' }) } },
            { key: 'return', id: 'menuItemReturnCertificate', label: 'Return For Correction', icon: <Icon as={Undo2} />, onSelect: () => { setTarget({ item: row, decision: 'return' }) } },
            { key: 'reject', id: 'menuItemRejectCertificate', label: 'Reject', icon: <Icon as={XCircle} />, tone: 'danger' as const, onSelect: () => { setTarget({ item: row, decision: 'reject' }) } },
          ]
        : []),
      ...(canReissue && row.status === 4 ? [{ key: 'reissue', id: 'menuItemReissueCertificate', label: 'Reissue', icon: <Icon as={RotateCcw} />, onSelect: () => { setTarget({ item: row, decision: 'reissue' }) } }] : []),
      { key: 'history', id: 'menuItemCertificateApprovalHistory', label: 'History', icon: <Icon as={History} />, onSelect: () => { setHistoryOf(row) } },
    ]),
  ], [access.canWrite, canReissue])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="Certificates requested by members for the sacramental registers of this parish." />
      <FilterBar>
        <Select id="filterCertificateApprovalStatus" label="Filter By Status" placeholder="All statuses" value={statusFilter} options={CERTIFICATE_APPROVAL_STATUS_FILTERS} onChange={selectStatus} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblCertificateApprovals"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="certificate-approvals"
        emptyTitle="No Certificate Requests"
        emptyDescription="Try another status or a different search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <CertificateDecisionDialog target={target} pageTitle={PAGE_TITLE} onClose={() => { setTarget(null) }} />
      <CertificateHistoryDialog item={historyOf} pageTitle={PAGE_TITLE} onClose={() => { setHistoryOf(null) }} />
    </Stack>
  )
  //#endregion
}
