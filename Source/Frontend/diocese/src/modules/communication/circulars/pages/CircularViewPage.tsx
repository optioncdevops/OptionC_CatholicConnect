import { useState } from 'react'
import { ArrowLeft, ArrowRight, Ban, ListChecks, Pencil, RotateCcw } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, StatCard, Stack, Text, MetricBar } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, RichTextView, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { CircularAttachmentsCard } from '../components/CircularAttachmentsCard'
import { CircularStatusBadges } from '../components/CircularStatusBadges'
import { CircularStatusDialog, type CircularStatusTarget } from '../components/CircularStatusDialog'
import { useCircularItem } from '../hooks/useCircular'
import { CIRCULARS_PATH, attachmentsOf, circularFileOf, circularIdFromState, circularIssueText, isPublishedCircular, isWithdrawnCircular } from '../utils/circularUtils'
import { CircularOpenButton } from './partials/CircularOpenButton'

const PAGE_TITLE = 'Circulars'

/**
 * One circular read only (`/view-circular`, the id in `location.state`): the number, the title, the badges (Featured, Withdrawn, Superseded with a link to the new
 * circular, a link to the circular it supersedes), issued by, category, language, the dates, the read-out instruction, the short description, the content, Open
 * Circular (the PDF saved under its original name), the attachments, the publishing window and the audience. For a manager a circular that requires acknowledgment
 * shows the acknowledgment summary with a link to the report. Edit and Withdraw / Republish only where the API says `isEditable`.
 */
export default function CircularViewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const id = circularIdFromState(state)
  const access = useFeatureAccess(CIRCULARS_PATH)
  const circular = useCircularItem(id)
  //#endregion

  //#region States
  const [toToggle, setToToggle] = useState<CircularStatusTarget | null>(null)
  //#endregion

  //#region Handlers
  const openCircular = (circularId: number) => { void navigate('/view-circular', { state: { id: circularId } }) }
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={CIRCULARS_PATH} replace />
  if (circular.isLoading) return <PageSpinner />
  if (circular.error || !circular.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(circular.error)}</Alert>
  const { item, parishes, roles, files, acknowledgment } = circular.data
  const attachments = attachmentsOf(files)
  const canManage = access.canWrite && item.isEditable
  const canToggle = canManage && (isPublishedCircular(item.status) || isWithdrawnCircular(item.status))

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
              <Show when={item.isAcknowledgmentRequired}>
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
        {acknowledgment
          ? (
              <SecondaryCard
                id="sectionCircularAcknowledgmentSummary"
                title="Acknowledgment"
                actions={<Button id="btnViewCircularAcknowledgments" variant="outline" size="sm" startIcon={<Icon as={ListChecks} />} onClick={() => { void navigate('/circular-acknowledgments', { state: { id: item.id } }) }}>View Report</Button>}
              >
                <MetricBar>
                  <StatCard id="txtCircularAcknowledgmentTotal" label="Total" value={intToText(acknowledgment.total)} />
                  <StatCard id="txtCircularAcknowledgmentAcknowledged" label="Acknowledged" value={intToText(acknowledgment.acknowledged)} tone="primary" />
                  <StatCard id="txtCircularAcknowledgmentPending" label="Pending" value={intToText(acknowledgment.pending)} tone="warning" />
                  <StatCard id="txtCircularAcknowledgmentOverdue" label="Overdue" value={intToText(acknowledgment.overdue)} tone="danger" />
                </MetricBar>
              </SecondaryCard>
            )
          : null}
        <Show when={attachments.length > 0}>
          <CircularAttachmentsCard circularId={item.id} attachments={attachments} canWrite={false} pageTitle={PAGE_TITLE} level="secondary" />
        </Show>
        <SecondaryCard id="sectionCircularAudienceView" title="Publishing And Audience">
          <Grid cols={2}>
            <Fact id="txtCircularPublishAt" label="Publish At" value={formatDateTime(item.publishAt)} />
            <Fact id="txtCircularExpiresAt" label="Expires At" value={formatDateTime(item.expiresAt)} />
            <Fact id="txtCircularParishes" label="Parishes" value={item.allParishes ? 'All Parishes' : joinFilled(parishes.map((parish) => parish.name))} />
            <Fact id="txtCircularRoles" label="Roles" value={roles.length === 0 ? 'Every Role' : joinFilled(roles.map((role) => role.name))} />
          </Grid>
        </SecondaryCard>
      </PagePanel>
      <CircularStatusDialog target={toToggle} pageTitle={PAGE_TITLE} onClose={() => { setToToggle(null) }} />
    </Stack>
  )
  //#endregion
}
