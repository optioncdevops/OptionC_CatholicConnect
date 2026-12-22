import { useState } from 'react'
import { ArrowLeft, ArrowRight, Ban, CheckCheck, Pencil, RotateCcw } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, PageSpinner, SecondaryCard, RichTextView } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { CircularAttachmentsCard } from '../components/CircularAttachmentsCard'
import { CircularStatusBadges } from '../components/CircularStatusBadges'
import { CircularStatusDialog, type CircularStatusTarget } from '../components/CircularStatusDialog'
import { useAcknowledgeCircular } from '../hooks/useAcknowledgeCircular'
import { useCircularItem } from '../hooks/useCircular'
import { CIRCULARS_PATH, attachmentsOf, circularFileOf, circularIdFromState, circularIssueText, isPublishedCircular, isWithdrawnCircular } from '../utils/circularUtils'
import { CircularOpenButton } from './partials/CircularOpenButton'

const PAGE_TITLE = 'Circulars'

/**
 * One circular read only (`/view-circular`, the id in `location.state`): the number, the title, the badges (Diocese, Featured, Withdrawn, Superseded with a link to the
 * new circular, a link to the circular it supersedes), issued by, category, language, the dates, the read-out instruction, the short description, the content, Open
 * Circular (the PDF saved under its original name) and the attachments. A diocese circular that requires acknowledgment shows this parish's acknowledgment, or
 * Acknowledge (asked first) for a Read/Write user while it is published. Edit and Withdraw / Republish only where the API says `isEditable`.
 */
export default function CircularViewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const id = circularIdFromState(state)
  const access = useFeatureAccess(CIRCULARS_PATH)
  const circular = useCircularItem(id)
  const acknowledge = useAcknowledgeCircular()
  //#endregion

  //#region States
  const [toToggle, setToToggle] = useState<CircularStatusTarget | null>(null)
  const [confirmAcknowledge, setConfirmAcknowledge] = useState(false)
  //#endregion

  //#region Handlers
  const openCircular = (circularId: number) => { void navigate('/view-circular', { state: { id: circularId } }) }

  const acknowledgeCircular = () => {
    if (id === undefined) return
    acknowledge.mutate(id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setConfirmAcknowledge(false) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setConfirmAcknowledge(false) },
    })
  }
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={CIRCULARS_PATH} replace />
  if (circular.isLoading) return <PageSpinner />
  if (circular.error || !circular.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(circular.error)}</Alert>
  const { item, files, acknowledgment } = circular.data
  const attachments = attachmentsOf(files)
  const canManage = access.canWrite && item.isEditable
  const canToggle = canManage && (isPublishedCircular(item.status) || isWithdrawnCircular(item.status))
  const needsAcknowledgment = item.isDiocese && item.isAcknowledgmentRequired
  const canAcknowledge = needsAcknowledgment && acknowledgment === null && access.canWrite && isPublishedCircular(item.status)

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Show when={canManage}>
              <Button id="btnEditCircular" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate('/edit-circular', { state: { id: item.id } }) }}>Edit</Button>
            </Show>
            <Show when={canToggle}>
              <Button id={isWithdrawnCircular(item.status) ? 'btnRepublishCircular' : 'btnWithdrawCircular'} variant="outline" startIcon={<Icon as={isWithdrawnCircular(item.status) ? RotateCcw : Ban} />} onClick={() => { setToToggle({ id: item.id, title: item.title, status: item.status }) }}>
                {isWithdrawnCircular(item.status) ? 'Republish' : 'Withdraw'}
              </Button>
            </Show>
            <Button id="btnBackToCirculars" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(CIRCULARS_PATH) }}>Back</Button>
          </Row>
        }
      />
      <PagePanel>
        <SecondaryCard id="sectionCircularView" title={item.title} description={circularIssueText(item.circularNumber, item.issueDate)}>
          <Stack gap={4}>
            <Row gap={2} wrap>
              <Badge tone="primary">{item.categoryName}</Badge>
              <Show when={item.isDiocese}><Badge tone="info">Diocese</Badge></Show>
              <Show when={item.isFeatured}><Badge tone="gold">Featured</Badge></Show>
              <CircularStatusBadges status={item.status} isSuperseded={item.supersededById !== null} showStatus={item.isEditable} />
            </Row>
            <Show when={item.supersededById !== null || item.supersedesId !== null}>
              <Row gap={2} wrap>
                <Show when={item.supersededById !== null}>
                  <Button id="btnViewSupersededBy" variant="ghost" size="sm" endIcon={<Icon as={ArrowRight} />} onClick={() => { if (item.supersededById !== null) openCircular(item.supersededById) }}>
                    {`Superseded By ${item.supersededByNumber ?? ''}`}
                  </Button>
                </Show>
                <Show when={item.supersedesId !== null}>
                  <Button id="btnViewSupersedes" variant="ghost" size="sm" endIcon={<Icon as={ArrowRight} />} onClick={() => { if (item.supersedesId !== null) openCircular(item.supersedesId) }}>
                    {`Supersedes ${item.supersedesNumber ?? ''}`}
                  </Button>
                </Show>
              </Row>
            </Show>
            <Grid cols={3}>
              <Fact id="txtCircularIssuedBy" label="Issued By" value={item.issuedByName} />
              <Fact id="txtCircularCategory" label="Category" value={item.categoryName} />
              <Fact id="txtCircularLanguage" label="Language" value={item.languageName} />
              <Fact id="txtCircularIssueDate" label="Issue Date" value={formatDate(item.issueDate)} />
              <Fact id="txtCircularEffectiveDate" label="Effective Date" value={formatDate(item.effectiveDate)} />
              <Show when={needsAcknowledgment}>
                <Fact id="txtCircularAcknowledgmentDueDate" label="Acknowledgment Due Date" value={formatDate(item.acknowledgmentDueDate)} />
              </Show>
            </Grid>
            <Show when={item.readOutInstruction}>
              <Alert tone="info" title="Read-Out Instruction">{item.readOutInstruction}</Alert>
            </Show>
            <Text id="txtCircularShortDescription" size="md" weight="semibold" breakWords>{item.shortDescription}</Text>
            <RichTextView id="txtCircularContent" value={item.content} />
            <Row gap={2} wrap>
              <CircularOpenButton id="btnOpenCircular" circularId={item.id} title={item.title} hasFile={item.hasFile} fileName={circularFileOf(files)?.originalName} pageTitle={PAGE_TITLE} />
            </Row>
          </Stack>
        </SecondaryCard>
        <Show when={needsAcknowledgment}>
          <SecondaryCard id="sectionCircularAcknowledgment" title="Acknowledgment">
            <Show
              when={acknowledgment}
              fallback={(
                <Row gap={3} wrap>
                  <Text id="txtCircularAcknowledgmentPending" as="span" tone="muted">This Parish Has Not Acknowledged This Circular Yet.</Text>
                  <Show when={canAcknowledge}>
                    <Button id="btnAcknowledgeCircular" startIcon={<Icon as={CheckCheck} />} onClick={() => { setConfirmAcknowledge(true) }}>Acknowledge</Button>
                  </Show>
                </Row>
              )}
            >
              <Text id="txtCircularAcknowledged">{acknowledgment ? `Acknowledged on ${formatDateTime(acknowledgment.acknowledgedAt)} by ${acknowledgment.acknowledgedByName}` : ''}</Text>
            </Show>
          </SecondaryCard>
        </Show>
        <Show when={attachments.length > 0}>
          <CircularAttachmentsCard circularId={item.id} attachments={attachments} canWrite={false} pageTitle={PAGE_TITLE} />
        </Show>
        <CircularStatusDialog target={toToggle} pageTitle={PAGE_TITLE} onClose={() => { setToToggle(null) }} />
        <ConfirmDialog
          id="dlgAcknowledgeCircular"
          open={confirmAcknowledge}
          title="Acknowledge Circular"
          message="Are you sure to acknowledge this Circular for the whole parish? This cannot be undone."
          recordName={item.title}
          confirmLabel="Acknowledge"
          loading={acknowledge.isPending}
          onConfirm={acknowledgeCircular}
          onCancel={() => { setConfirmAcknowledge(false) }}
        />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
