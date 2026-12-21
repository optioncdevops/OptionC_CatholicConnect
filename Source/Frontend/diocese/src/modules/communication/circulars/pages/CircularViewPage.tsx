import { useState } from 'react'
import { ArrowLeft, ArrowRight, Ban, CalendarCheck, Globe, Hash, ListChecks, Pencil, RotateCcw, Tag, UserRound } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Row, Show, StatCard, Stack } from '@app/components/layout'
import { Alert, Badge, Button, CollapsibleCard, Icon, IconFact, PageSpinner, RecordHero, RecordSection, RichTextView } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { CircularAttachmentsCard } from '../components/CircularAttachmentsCard'
import { CircularStatusBadges } from '../components/CircularStatusBadges'
import { CircularStatusDialog, type CircularStatusTarget } from '../components/CircularStatusDialog'
import { useCircularItem } from '../hooks/useCircular'
import { CIRCULARS_PATH, attachmentsOf, circularFileOf, circularIdFromState, isPublishedCircular, isWithdrawnCircular } from '../utils/circularUtils'
import { CircularOpenButton } from './partials/CircularOpenButton'

const PAGE_TITLE = 'Circulars'

/**
 * One circular read only (`/view-circular`, the id in `location.state`), in the Communication view layout: the hero (issue date tile, category, Featured, Withdrawn,
 * Superseded with a link to the new circular, a link to the circular it supersedes, the title, the short description, the number, issued by, language and dates
 * as facts, the read-out instruction, the content, Open Circular), then the acknowledgment summary for a manager of a circular that requires it (with a link to
 * the report), the attachments, the publishing window and the audience. Edit and Withdraw / Republish only where the API says `isEditable`.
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
      <RecordHero
        id="sectionCircularView"
        date={item.issueDate}
        badges={
          <>
            <CircularStatusBadges status={item.status} isSuperseded={item.supersededById !== null} showStatus={item.isEditable} />
            <Badge tone="primary">{item.categoryName}</Badge>
            <Show when={item.isFeatured}><Badge tone="gold">Featured</Badge></Show>
          </>
        }
        title={item.title}
        subtitle={item.shortDescription}
        facts={
          <>
            <IconFact id="txtCircularNumber" icon={Hash} label="Circular Number" value={item.circularNumber} hint={formatDate(item.issueDate)} />
            <IconFact id="txtCircularIssuedBy" icon={UserRound} label="Issued By" value={item.issuedByName} />
            <IconFact id="txtCircularCategory" icon={Tag} label="Category" value={item.categoryName} hint={item.languageName} />
            <IconFact id="txtCircularEffectiveDate" icon={CalendarCheck} label="Effective Date" value={formatDate(item.effectiveDate)} />
            <Show when={item.isAcknowledgmentRequired}>
              <IconFact id="txtCircularAcknowledgmentDueDate" icon={ListChecks} label="Acknowledgment Due Date" value={formatDate(item.acknowledgmentDueDate)} />
            </Show>
          </>
        }
      >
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
        <Show when={item.readOutInstruction}>
          <Alert tone="info" title="Read-Out Instruction">{item.readOutInstruction}</Alert>
        </Show>
        <RecordSection id="sectionCircularAbout" title="About The Circular">
          <RichTextView id="txtCircularContent" value={item.content} />
        </RecordSection>
        <Row gap={2} wrap>
          <CircularOpenButton id="btnOpenCircular" circularId={item.id} title={item.title} hasFile={item.hasFile} fileName={circularFileOf(files)?.originalName} pageTitle={PAGE_TITLE} />
        </Row>
      </RecordHero>
      {acknowledgment
        ? (
            <CollapsibleCard id="sectionCircularAcknowledgmentSummary" icon={ListChecks} title="Acknowledgment">
              <Stack gap={4}>
                <Grid cols="kpi">
                  <StatCard id="txtCircularAcknowledgmentTotal" label="Total" value={intToText(acknowledgment.total)} />
                  <StatCard id="txtCircularAcknowledgmentAcknowledged" label="Acknowledged" value={intToText(acknowledgment.acknowledged)} tone="primary" />
                  <StatCard id="txtCircularAcknowledgmentPending" label="Pending" value={intToText(acknowledgment.pending)} tone="warning" />
                  <StatCard id="txtCircularAcknowledgmentOverdue" label="Overdue" value={intToText(acknowledgment.overdue)} tone="danger" />
                </Grid>
                <Row gap={2}>
                  <Button id="btnViewCircularAcknowledgments" variant="outline" size="sm" startIcon={<Icon as={ListChecks} />} onClick={() => { void navigate('/circular-acknowledgments', { state: { id: item.id } }) }}>View Report</Button>
                </Row>
              </Stack>
            </CollapsibleCard>
          )
        : null}
      <Show when={attachments.length > 0}>
        <CircularAttachmentsCard circularId={item.id} attachments={attachments} canWrite={false} pageTitle={PAGE_TITLE} />
      </Show>
      <CollapsibleCard id="sectionCircularAudienceView" icon={Globe} title="Publishing And Audience">
        <Grid cols={4}>
          <Fact id="txtCircularPublishAt" label="Published At" value={formatDateTime(item.publishAt)} />
          <Fact id="txtCircularExpiresAt" label="Expires At" value={item.expiresAt ? formatDateTime(item.expiresAt) : 'No Expiration'} />
          <Fact id="txtCircularParishes" label="Parishes" value={item.allParishes ? 'All Parishes' : joinFilled(parishes.map((parish) => parish.name))} />
          <Fact id="txtCircularRoles" label="Roles" value={roles.length === 0 ? 'Every Role' : joinFilled(roles.map((role) => role.name))} />
        </Grid>
      </CollapsibleCard>
      <CircularStatusDialog target={toToggle} pageTitle={PAGE_TITLE} onClose={() => { setToToggle(null) }} />
    </Stack>
  )
  //#endregion
}
