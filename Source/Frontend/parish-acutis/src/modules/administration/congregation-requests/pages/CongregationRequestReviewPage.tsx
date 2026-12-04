import { useMemo, useState } from 'react'
import { ArrowLeft, Check, Link, X } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FormActions, Select, type Option } from '@app/components/formControls'
import { Fact, Grid, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, PageSpinner, SecondaryCard } from '@app/components/ui'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { appConfig } from '@app/config/app.config'
import { formatDate } from '@app/utilities/dateFormat'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useApproveCongregationRequest, useCongregationRequest, useLinkCongregationOptions } from '../hooks/useCongregationRequests'
import type { SimilarCongregation } from '../types/CongregationRequest.types'
import { CONGREGATION_REQUEST_PATHS, CONGREGATION_REQUEST_STATUS_TONE, DIOCESAN_RIGHT, MEN_TYPE, PENDING_STATUS, clericalLabel, requestIdFromState, requestStatusLabel, requestTypeLabel, rightLabel, statedFormLabel, statedRightLabel } from '../utils/congregationRequestUtils'
import RejectRequestModal from './partials/RejectRequestModal'

/** The same title as the list and its menu entry (as Diocese Details and Parish Details), so the page keeps its name when a request is opened. */
const PAGE_TITLE = 'Congregation Requests'

/**
 * The review of one request (`/congregation-request`, the id in `location.state`), all in one page panel under the title: the request, the similar congregations already in the
 * master, then Approve As New, Link To Existing (a congregation of the same type, picked from the master) or Reject (with a note), in the panel's footer bar.
 */
export default function CongregationRequestReviewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = requestIdFromState(location.state)
  const access = useFeatureAccess(CONGREGATION_REQUEST_PATHS.list)
  const review = useCongregationRequest(id)
  const approve = useApproveCongregationRequest(id)
  //#endregion

  //#region States
  const [linkId, setLinkId] = useState<string | null>(null)
  /** The congregation picked for Link To Existing, kept so its label stays when a new search no longer lists it. */
  const [linkChoice, setLinkChoice] = useState<Option | null>(null)
  const [linkSearch, setLinkSearch] = useState('')
  const [confirm, setConfirm] = useState<'new' | 'link' | null>(null)
  const [rejectOpen, setRejectOpen] = useState(false)
  //#endregion

  //#region Functions
  const request = review.data?.request
  const canReview = access.canWrite && request?.status === PENDING_STATUS
  const debouncedSearch = useDebounce(linkSearch, appConfig.searchDebounceMs)
  const linkOptions = useLinkCongregationOptions(request?.congregationType ?? 0, debouncedSearch, canReview)
  const similar = review.data?.similarCongregations
  const pickerOptions = useMemo(() => {
    const found = (linkOptions.data ?? []).map((option) => ({ value: idToText(option.id), label: option.abbreviation ? `${option.name} (${option.abbreviation})` : option.name }))
    const fromSimilar = (similar ?? []).filter((item) => item.isActive && !found.some((option) => option.value === idToText(item.id))).map((item) => ({ value: idToText(item.id), label: item.abbreviation ? `${item.name} (${item.abbreviation})` : item.name }))
    const listed = [...found, ...fromSimilar]
    return linkChoice && !listed.some((option) => option.value === linkChoice.value) ? [linkChoice, ...listed] : listed
  }, [linkOptions.data, similar, linkChoice])
  const selectLink = (value: string | null) => {
    setLinkId(value)
    setLinkChoice(pickerOptions.find((option) => option.value === value) ?? null)
  }
  const back = () => { void navigate(CONGREGATION_REQUEST_PATHS.list) }
  //#endregion

  //#region Handlers
  const handleApprove = () => {
    const congregationId = confirm === 'link' ? toPositiveInt(linkId) ?? null : null
    approve.mutate(congregationId, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setConfirm(null); back() },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setConfirm(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SimilarCongregation>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'abbreviation', header: 'Abbreviation', accessorFn: (row) => row.abbreviation ?? '' },
    { id: 'right', header: 'Canonical Right', accessorFn: (row) => rightLabel(row.canonicalRight) },
    { id: 'dioceses', header: 'Dioceses', accessorKey: 'dioceseCount' },
    { id: 'isActive', header: 'Active', accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive') },
  ], [])
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={CONGREGATION_REQUEST_PATHS.list} replace />
  if (review.isLoading) return <PageSpinner />
  if (review.error || !request) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(review.error)}</Alert>

  const actionBar = (
    <FormActions variant="footer">
      <Show when={canReview}>
        <Button startIcon={<Icon as={Check} />} id="btnApproveAsNew" variant="primary" onClick={() => { setConfirm('new') }}>Approve As New</Button>
        <Button startIcon={<Icon as={Link} />} id="btnLinkToExisting" variant="primary" disabled={linkId === null} onClick={() => { setConfirm('link') }}>Link To Existing</Button>
        <Button startIcon={<Icon as={X} />} id="btnReject" variant="danger" onClick={() => { setRejectOpen(true) }}>Reject</Button>
      </Show>
      <Button startIcon={<Icon as={ArrowLeft} />} id="btnCancelReview" variant="outline" onClick={back}>Cancel</Button>
    </FormActions>
  )

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel footer={actionBar}>
        <SecondaryCard id="cardRequest" title={request.name} actions={<Badge tone={CONGREGATION_REQUEST_STATUS_TONE[request.status]} dot>{requestStatusLabel(request.status)}</Badge>}>
          <Stack gap={4}>
            <Grid cols={3}>
              <Fact id="txtDiocese" label="Diocese" value={request.dioceseName} />
              <Fact id="txtType" label="Type" value={requestTypeLabel(request.congregationType)} />
              <Fact id="txtCanonicalRight" label="Canonical Right" value={statedRightLabel(request.canonicalRight)} />
              <Show when={request.canonicalRight === DIOCESAN_RIGHT}>
                <Fact id="txtHomeDiocese" label="Home Diocese" value={request.dioceseName} />
              </Show>
              <Fact id="txtInstituteForm" label="Form" value={statedFormLabel(request.instituteForm)} />
              <Show when={request.congregationType === MEN_TYPE}>
                <Fact id="txtClerical" label="Clerical Or Lay" value={clericalLabel(request.isClerical)} />
              </Show>
              <Fact id="txtAbbreviation" label="Abbreviation" value={request.abbreviation} />
              <Fact id="txtProvinceName" label="Province" value={request.provinceName} />
              <Fact id="txtWebsite" label="Website" value={request.website} />
              <Fact id="txtRequestedBy" label="Requested By" value={request.requestedByName} />
              <Fact id="txtRequestedOn" label="Requested On" value={formatDate(request.requestedAt)} />
              <Fact id="txtReviewedOn" label="Reviewed On" value={formatDate(request.reviewedAt)} />
              <Fact id="txtCongregation" label="Congregation" value={request.congregationName} />
            </Grid>
            <Stack gap={4}>
              <Fact id="txtNotes" label="Notes" value={request.notes} multiline />
              <Show when={request.reviewNote}>
                <Fact id="txtReviewNote" label="Review Note" value={request.reviewNote} multiline />
              </Show>
            </Stack>
          </Stack>
        </SecondaryCard>

        <DataTable
          id="tblSimilarCongregations"
          columns={columns}
          data={similar ?? []}
          getRowId={(row) => String(row.id)}
          searchable={false}
          emptyTitle="No Similar Congregations"
          emptyDescription="No congregation of this type in the master has a similar name or the same abbreviation."
          level="secondary"
        />

        <Show when={canReview}>
          <SecondaryCard id="cardLinkToExisting" title="Link To Existing">
            <Select
              id="ddlLinkCongregation"
              label="Congregation"
              placeholder="Select congregation"
              value={linkId}
              loading={linkOptions.isFetching}
              options={pickerOptions}
              onSearch={setLinkSearch}
              onChange={selectLink}
            />
          </SecondaryCard>
        </Show>
      </PagePanel>

      <ConfirmDialog
        id="dlgApproveRequest"
        open={confirm !== null}
        title={confirm === 'link' ? 'Link To Existing' : 'Approve As New'}
        message={confirm === 'link' ? 'Are you sure to approve this Request? The selected congregation is added to the diocese.' : 'Are you sure to approve this Request as a new congregation? It is created with its canonical right, form and clerical or lay, and added to the diocese.'}
        recordName={request.name}
        confirmLabel="Approve"
        loading={approve.isPending}
        onConfirm={handleApprove}
        onCancel={() => { setConfirm(null) }}
      />
      <RejectRequestModal requestId={id} open={rejectOpen} pageTitle={PAGE_TITLE} onClose={() => { setRejectOpen(false) }} onRejected={back} />
    </Stack>
  )
  //#endregion
}
