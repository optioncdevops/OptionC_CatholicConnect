import { useState } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { Check, History, Undo2, UserPlus } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, IdentityCard, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, PrimaryCard, SecondaryCard, Tooltip } from '@app/components/ui'
import { formatDate, formatDateTimeMedium } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useApplication } from '../hooks/useAdmissions'
import { ADMISSIONS_PATHS, STATUS_TONE } from '../utils/admissionsUtils'
import { ChecklistCard } from './partials/ChecklistCard'
import { AcceptModal, ReturnModal } from './partials/DecisionModals'

const PAGE_TITLE = 'Review Application'

/**
 * One application: who he is, his sponsor and path, the checklist of papers and the activity. Accept opens only when the application is Ready; Accept and
 * Return With Reason need the Formation Decisions group (an Admin with only Administration reads the file and updates the checklist).
 */
export default function ReviewApplicationPage() {
  //#region Hooks
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data: application, isLoading, error } = useApplication(id)
  //#endregion

  //#region States
  const [accepting, setAccepting] = useState(false)
  const [returning, setReturning] = useState(false)
  //#endregion

  //#region Render
  if (!id) return <Navigate to={ADMISSIONS_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  const closed = application?.status === 'Accepted' || application?.status === 'Returned'
  const ready = application?.status === 'Ready'
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={application ? `${PAGE_TITLE} · ${application.applicant}` : PAGE_TITLE}
        breadcrumbs={[{ label: 'Admissions', to: ADMISSIONS_PATHS.list }, { label: PAGE_TITLE }]}
        actions={application ? (
          <Show when={application.canDecide} fallback={<Badge tone="neutral">View Only · Accept And Return Need Formation Decisions</Badge>}>
            <Row gap={2}>
              <Tooltip content={ready || closed ? '' : 'Accept opens when every required item is received or waived.'}>
                <Button id="btnAcceptApplication" variant="success" startIcon={<Icon as={Check} />} disabled={!ready} onClick={() => { setAccepting(true) }}>Accept</Button>
              </Tooltip>
              <Button id="btnReturnApplication" variant="outline" startIcon={<Icon as={Undo2} />} disabled={closed} onClick={() => { setReturning(true) }}>Return With Reason</Button>
            </Row>
          </Show>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {application ? (
        <>
          <IdentityCard
            id="cardApplicant"
            title={application.applicant}
            subtitle={`${application.code} · ${application.source === 'Sent From Sponsor' ? `Sent From ${application.sponsorName}, Papers Included` : 'Paper Application'}`}
            icon={<Icon as={UserPlus} size="lg" />}
            facts={[{ label: 'Sponsor', value: `${application.sponsorName} (${application.sponsorType})` }, { label: 'Path', value: application.path }, { label: 'Start Year', value: application.startYear }]}
            aside={<Badge tone={STATUS_TONE[application.status]} dot>{application.status}</Badge>}
          />
          <Show when={application.status === 'Returned'}>
            <Alert tone="danger" title="Returned To Sponsor">{application.returnReason}</Alert>
          </Show>
          <Show when={application.status === 'Accepted'}>
            <Alert tone="success" title="Accepted">He is now a seminarian of this seminary (Seminarians, Phase 4). The sponsor was notified.</Alert>
          </Show>
          <Grid cols="2-1">
            <Stack gap={4}>
              <PrimaryCard id="cardApplicationDetails" title="Applicant">
                <Stack gap={4}>
                  <Grid cols={3}>
                    <Fact id="txtDateOfBirth" label="Date Of Birth" value={`${formatDate(application.dateOfBirth)} (Age ${intToText(application.age)})`} />
                    <Fact id="txtEmail" label="Email" value={application.email} />
                    <Fact id="txtPhone" label="Phone" value={application.phone} />
                    <Fact id="txtAddress" label="Address" value={`${application.address}, ${application.city}, ${application.state}`} />
                    <Fact id="txtParish" label="Home Parish" value={application.parish} />
                    <Fact id="txtReceivedOn" label="Received Date" value={formatDate(application.receivedOn)} />
                    <Fact id="txtSponsorContact" label="Sponsor Contact" value={application.sponsorContact} />
                    <Fact id="txtApprovalAuthority" label="Sponsor Approval Authority" value={application.approvalAuthority} />
                  </Grid>
                  <Show when={application.guardian}>
                    <SecondaryCard id="cardGuardian" title="Parent Or Guardian" description="Under 18: Safe Environment applies." actions={<Badge tone="warning">Minor</Badge>}>
                      <Grid cols={3}>
                        <Fact id="txtGuardianName" label="Name" value={application.guardian?.name} />
                        <Fact id="txtGuardianEmail" label="Email" value={application.guardian?.email} />
                        <Fact id="txtGuardianPhone" label="Phone" value={application.guardian?.phone} />
                      </Grid>
                    </SecondaryCard>
                  </Show>
                  <SecondaryCard id="cardEducation" title="Education History">
                    <Stack gap={1}>
                      {application.education.map((row) => <Text key={`${row.school}${row.years}`}>{row.school} · {row.program} · {row.years}</Text>)}
                    </Stack>
                  </SecondaryCard>
                  <Show when={application.priorFormation}>
                    <SecondaryCard id="cardPriorFormation" title="Prior Formation" actions={application.startingStageOther ? <Badge tone="info">Asks To Start In Another Stage</Badge> : undefined}>
                      <Stack gap={1}>
                        <Text>{application.priorFormation}</Text>
                        <Show when={application.startingStageOther}><Text size="xs" tone="muted">Reason: {application.startingStageReason}</Text></Show>
                      </Stack>
                    </SecondaryCard>
                  </Show>
                </Stack>
              </PrimaryCard>
              <ChecklistCard application={application} />
            </Stack>
            <PrimaryCard id="cardActivity" title="Activity" actions={<Icon as={History} />}>
              <Stack gap={3}>
                {[...application.activity].reverse().map((entry) => (
                  <Stack key={`${entry.at}${entry.text}`} gap={0}>
                    <Text>{entry.text}</Text>
                    <Text size="xs" tone="muted">{entry.by} · {formatDateTimeMedium(entry.at)}</Text>
                  </Stack>
                ))}
              </Stack>
            </PrimaryCard>
          </Grid>
          <AcceptModal application={application} open={accepting} onClose={() => { setAccepting(false) }} />
          <ReturnModal application={application} open={returning} onClose={() => { setReturning(false) }} />
        </>
      ) : null}
    </Stack>
  )
  //#endregion
}
