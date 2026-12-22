import { useState } from 'react'
import { CalendarDays, Check, Cross, Download, Mail, Pencil, Phone, Plus, Search, Trash2, X } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, downloadCsv } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DatePicker, InputField, Select, type DateRange } from '@app/components/formControls'
import { Divider, Grid, Grow, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, IconBadge, IconButton, PageSpinner, Skeleton, TertiaryCard } from '@app/components/ui'
import { Card, KpiCard } from '@app/components/workspace'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { intToText } from '@app/utilities/valueConvert'
import { ContentPager } from '../../../communication/prayer-content/pages/partials/ContentPager'
import { useDeleteMassRequest, useMassRequestOptions, useMassRequests } from '../hooks/useMassRequests'
import type { MassRequestRow } from '../types/MassRequest.types'
import {
  MASS_REQUEST_PATHS,
  MASS_REQUEST_STATUS_OPTIONS,
  isRequested,
  massRequestStatusText,
  massRequestStatusTone,
  massRequestsCsv,
  requesterKindText,
  toMassRequestQuery,
} from '../utils/massRequestUtils'
import { MassRequestDecisionDialog, type MassRequestDecision } from './partials/MassRequestDecisionDialog'

const PAGE_TITLE = 'Mass Requests'

const NO_RANGE: DateRange = { from: '', to: '' }

/** The search wait in milliseconds before the list is asked again. */
const SEARCH_DELAY_MS = 300

/** The requests a page of cards can hold (a multiple of three, the cards of a row), and the number a page starts with. */
const REQUEST_PAGE_SIZES: readonly number[] = Object.freeze([6, 12, 18])
const DEFAULT_REQUEST_PAGE_SIZE = 6

/**
 * Mass Requests (legacy `mass-requests`, feature 62, owner decision O7): staff see the requests the API answers for the parish as cards, filtered by status and
 * request date (no church filter: the Parish app offers no mission parish), searched (a prefix of the requester's name, the dedicated to or the intention) and
 * paged on the server (`requestedAt` newest first); they approve with the amount or reject with the reason (the legacy did this on New Registrations). A
 * parishioner of role 10 (the member view, from the API's options) sees only the own requests without the requester and contact facts and never decides. Edit and
 * Delete are offered only while a request is Requested; the API checks every rule again.
 */
export default function MassRequestListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(MASS_REQUEST_PATHS.list)
  const options = useMassRequestOptions()
  const remove = useDeleteMassRequest()
  //#endregion

  //#region States
  const [search, setSearch] = useState('')
  const [pageIndex, setPageIndex] = useState(0)
  const [pageSize, setPageSize] = useState(DEFAULT_REQUEST_PAGE_SIZE)
  const [status, setStatus] = useState('')
  const [range, setRange] = useState<DateRange>(NO_RANGE)
  const [toDelete, setToDelete] = useState<MassRequestRow | null>(null)
  const [toDecide, setToDecide] = useState<MassRequestRow | null>(null)
  const [decision, setDecision] = useState<MassRequestDecision>('approve')
  const term = useDebounce(search.trim(), SEARCH_DELAY_MS)
  const query = toMassRequestQuery({ ...INITIAL_TABLE_STATE, pageIndex, pageSize, search: term, sorting: [{ id: 'requestedAt', desc: true }] }, status, range)
  const { data, isLoading, error } = useMassRequests(query)
  //#endregion

  //#region Functions
  const isMemberView = options.data?.isMemberView === true
  const canDecide = access.canWrite && !isMemberView
  const items = data?.items ?? []
  //#endregion

  //#region Handlers
  const changeStatus = (value: string) => { setStatus(value); setPageIndex(0) }
  const changeRange = (value: DateRange) => { setRange(value); setPageIndex(0) }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (items.length === 1 && pageIndex > 0) setPageIndex(pageIndex - 1)
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  if (options.isLoading) return <PageSpinner />
  const filtered = term !== '' || status !== '' || range.from !== '' || range.to !== ''

  return (
    <Stack gap={6}>
      <Show when={isMemberView}>
        <Alert id="txtMassRequestSteps" tone="info" title="How It Works">The parish office approves or rejects each request. The status on each card shows the answer.</Alert>
      </Show>
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <Card
        id="cardMassRequests"
        header="band"
        title={PAGE_TITLE}
        description={isMemberView ? 'Your requests for a Mass to be offered.' : 'Review and manage requests for Mass intentions.'}
        icon={<Icon as={Cross} />}
        actions={access.canWrite
          ? <Button id="btnAddMassRequest" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(MASS_REQUEST_PATHS.add) }}>Add Mass Request</Button>
          : undefined}
      >
        <Stack gap={4}>
          <Grid cols={5} align="center">
            <InputField id="txtSearchMassRequests" type="search" label="Search Requests" hideLabel placeholder="Search requests..." startIcon={<Icon as={Search} size="sm" />} value={search} onChange={(event) => { setSearch(event.target.value); setPageIndex(0) }} />
            <Select id="filterStatus" label="Approval Status" hideLabel value={status} placeholder="All Status" options={[...MASS_REQUEST_STATUS_OPTIONS]} onChange={(value) => { changeStatus(value ?? '') }} />
            <DatePicker name="filterRequestDateFrom" label="Request Date From" hideLabel placeholder="Request Date From" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" maxDate={range.to || undefined} value={range.from} onChange={(from) => { changeRange({ ...range, from }) }} />
            <DatePicker name="filterRequestDateTo" label="Request Date To" hideLabel placeholder="Request Date To" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" minDate={range.from || undefined} value={range.to} onChange={(to) => { changeRange({ ...range, to }) }} />
            <Button id="btnExportMassRequests" variant="outline" aria-label="Export" title="Export" startIcon={<Icon as={Download} />} disabled={items.length === 0} onClick={() => { downloadCsv(massRequestsCsv(items, isMemberView), 'mass-requests') }} />
          </Grid>
          <Show when={isLoading}>
            <Skeleton />
          </Show>
          <Show when={!isLoading && items.length === 0}>
            <EmptyState title="No Mass Requests Found" description={filtered ? 'Try different filters.' : access.canWrite ? 'Add a mass request to start.' : 'No mass request is recorded yet.'} />
          </Show>
          <Grid cols="cards-3">
            {items.map((row) => {
              const key = intToText(row.id)
              const open = isRequested(row)
              const decided = row.decidedAt ? formatDate(row.decidedAt) : ''
              const canChange = open && access.canWrite
              const canAnswer = open && canDecide
              return (
                <TertiaryCard
                  key={row.id}
                  id={`cardMassRequest${key}`}
                  footer={canChange || canAnswer ? (
                    <Row gap={2} wrap justify="between">
                      <Row gap={2} wrap>
                        <Show when={canAnswer}>
                          <Button id={`btnApproveMassRequest${key}`} size="sm" startIcon={<Icon as={Check} size="sm" />} onClick={() => { setDecision('approve'); setToDecide(row) }}>Approve</Button>
                          <Button id={`btnRejectMassRequest${key}`} size="sm" variant="outline" startIcon={<Icon as={X} size="sm" />} onClick={() => { setDecision('reject'); setToDecide(row) }}>Reject</Button>
                        </Show>
                      </Row>
                      <Show when={canChange}>
                        <Row gap={1}>
                          <IconButton id={`ibtnEditMassRequest${key}`} label={`Edit the request ${row.intention}`} tip="Edit" tone="primary" icon={<Icon as={Pencil} size="sm" />} onClick={() => { void navigate(MASS_REQUEST_PATHS.edit, { state: { id: row.id } }) }} />
                          <IconButton id={`ibtnDeleteMassRequest${key}`} label={`Delete the request ${row.intention}`} tip="Delete" tone="danger" icon={<Icon as={Trash2} size="sm" />} onClick={() => { setToDelete(row) }} />
                        </Row>
                      </Show>
                    </Row>
                  ) : undefined}
                >
                  <Stack gap={3}>
                    <Row gap={2} justify="between" align="start">
                      <Row gap={2} align="start">
                        <IconBadge size="md" tone="primary" icon={<Icon as={Cross} />} />
                        <Text size="md" weight="semibold" breakWords>{row.intention}</Text>
                      </Row>
                      <Badge tone={massRequestStatusTone(row.status)}>{massRequestStatusText(row.status)}</Badge>
                    </Row>
                    <KpiCard id={`kpiMassRequestDate${key}`} label="First Choice Date" value={formatDate(row.firstChoiceDate)} icon={<Icon as={CalendarDays} />} tone="primary" />
                    <Grid cols={2}>
                      <Show when={!isMemberView}>
                        <Stack gap={0}>
                          <Text size="xs" tone="muted">{`Requested By (${requesterKindText(row.requesterKind)})`}</Text>
                          <Text size="sm" weight="semibold" breakWords>{row.requesterName}</Text>
                        </Stack>
                      </Show>
                      <Stack gap={0}>
                        <Text size="xs" tone="muted">Dedicated To</Text>
                        <Text size="sm" weight="semibold" breakWords>{row.dedicatedTo || '-'}</Text>
                      </Stack>
                    </Grid>
                    <Divider />
                    <Show when={!isMemberView && row.email}>
                      <Row gap={2}>
                        <Icon as={Mail} size="sm" />
                        <Text size="sm" breakWords>{row.email}</Text>
                      </Row>
                    </Show>
                    <Show when={!isMemberView && row.mobile}>
                      <Row gap={2}>
                        <Icon as={Phone} size="sm" />
                        <Text size="sm">{row.mobile}</Text>
                      </Row>
                    </Show>
                    <Show when={!isMemberView && row.familyName}>
                      <Text size="sm">{`Family: ${row.familyName ?? ''}`}</Text>
                    </Show>
                    <Show when={!isMemberView}>
                      <Text size="sm">{`Parish: ${row.churchName}`}</Text>
                    </Show>
                    <Show when={row.secondChoiceDate}>
                      <Text size="sm">{`Second Choice Date: ${formatDate(row.secondChoiceDate)}`}</Text>
                    </Show>
                    <Show when={row.paymentAmount !== null && row.paymentAmount !== undefined}>
                      <Text size="sm">{`Amount: ${formatAmount(row.paymentAmount ?? 0)}`}</Text>
                    </Show>
                    <Show when={decided}>
                      <Text size="sm">{row.decisionReason ? `Responded on ${decided}: ${row.decisionReason}` : `Responded on ${decided}`}</Text>
                    </Show>
                    <Text size="sm" tone="muted">{`Requested on ${formatDate(row.requestedAt)}`}</Text>
                  </Stack>
                </TertiaryCard>
              )
            })}
          </Grid>
          <Grow>
            <ContentPager id="pgMassRequests" noun="requests" singularNoun="request" pageIndex={pageIndex} pageSize={pageSize} total={data?.totalCount ?? 0} pageSizes={REQUEST_PAGE_SIZES} onPageChange={setPageIndex} onPageSizeChange={(size) => { setPageSize(size); setPageIndex(0) }} perPageLabel="Requests Per Page" />
          </Grow>
        </Stack>
      </Card>
      <ConfirmDialog
        id="dlgDeleteMassRequest"
        open={toDelete !== null}
        title="Delete Mass Request"
        message="Are you sure to delete this Mass Request?"
        recordName={toDelete ? formatDate(toDelete.firstChoiceDate) : undefined}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
      <MassRequestDecisionDialog request={toDecide} decision={decision} pageTitle={PAGE_TITLE} onClose={() => { setToDecide(null) }} />
    </Stack>
  )
  //#endregion
}
