import { useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { Check, History, Pencil, Undo2, UserPlus } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, IdentityCard, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, SecondaryCard, TertiaryCard, Tooltip } from '@app/components/ui'
import { formatDate, formatDateTimeMedium } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useApplication } from '../hooks/useAdmissions'
import { ADMISSIONS_PATHS, asksOtherStage, isSentFromSponsor, pathLabel, sponsorTypeLabel, stageLabel, statusLabel, statusTone, yesNoLabel } from '../utils/admissionsUtils'
import { APPLICATION_STATUS } from '../validators/Admissions.validator'
import { ChecklistCard } from './partials/ChecklistCard'
import { AcceptModal, ReturnModal } from './partials/DecisionModals'

const PAGE_TITLE = 'Review Application'

/**
 * One application: who he is, his sponsor and path, the checklist of papers and the activity. Accept opens only when the application is Ready; Accept and
 * Return With Reason need the Formation Decisions group (an Admin with only Administration reads the file and updates the checklist).
 */
export default function ReviewApplicationPage() {
  //#region Hooks
  const navigate = useNavigate()
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data: detail, isLoading, error } = useApplication(id)
  //#endregion

  //#region States
  const [accepting, setAccepting] = useState(false)
  const [returning, setReturning] = useState(false)
  //#endregion

  //#region Render
  if (!id) return <Navigate to={ADMISSIONS_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  const application = detail?.application
  const applicant = application ? [application.firstName, application.middleName, application.lastName].filter((part) => part && part.trim() !== '').join(' ') : ''
  const closed = application?.status === APPLICATION_STATUS.accepted || application?.status === APPLICATION_STATUS.returned
  const ready = application?.status === APPLICATION_STATUS.ready
  const address = application ? [application.addressLine, application.city, application.stateName, application.zipCode, application.countryName].filter((part) => part && part.trim() !== '').join(', ') : ''
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={application ? `${PAGE_TITLE} · ${applicant}` : PAGE_TITLE}
        breadcrumbs={[{ label: 'Admissions', to: ADMISSIONS_PATHS.list }, { label: PAGE_TITLE }]}
        actions={application ? (
          <Row gap={2}>
          <Show when={!closed}>
            <Button id="btnEditApplication" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(ADMISSIONS_PATHS.edit, { state: { id: application.id } }) }}>Edit Application</Button>
          </Show>
          <Show when={application.canDecide} fallback={<Badge tone="neutral">View Only · Accept And Return Need Formation Decisions</Badge>}>
            <Row gap={2}>
              <Tooltip content={ready || closed ? '' : 'Accept opens when every required item is received or waived.'}>
                <Button id="btnAcceptApplication" variant="success" startIcon={<Icon as={Check} />} disabled={!ready} onClick={() => { setAccepting(true) }}>Accept</Button>
              </Tooltip>
              <Button id="btnReturnApplication" variant="outline" startIcon={<Icon as={Undo2} />} disabled={closed} onClick={() => { setReturning(true) }}>Return With Reason</Button>
            </Row>
          </Show>
          </Row>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {detail && application ? (
        <>
          <PagePanel>
            <IdentityCard
              id="cardApplicant"
              title={applicant}
              subtitle={`${application.applicationNumber} · ${isSentFromSponsor(application.source) ? `Sent From ${application.sentByName ?? application.sponsorName ?? ''}, Papers Included` : 'Paper Application'}`}
              icon={<Icon as={UserPlus} size="lg" />}
              facts={[
                { label: 'Sponsor', value: `${application.sponsorName ?? ''} (${sponsorTypeLabel(application.sponsorType)})` }, { label: 'Path', value: pathLabel(application.path) },
                { label: 'Start Year', value: application.startYear },
              ]}
              aside={<Badge tone={statusTone(application.status)} dot>{statusLabel(application.status)}</Badge>}
            />
            <Show when={application.status === APPLICATION_STATUS.returned}>
              <Alert tone="danger" title="Returned To Sponsor">{application.returnReason}</Alert>
            </Show>
            <Show when={application.status === APPLICATION_STATUS.accepted}>
              <Alert tone="success" title="Accepted">He is now a seminarian of this seminary. The sponsor was notified.</Alert>
            </Show>
            <Grid cols="2-1">
              <Stack gap={4}>
                <SecondaryCard id="cardApplicationDetails" title="Applicant">
                  <Stack gap={4}>
                    <Grid cols={3}>
                      <Fact id="txtDateOfBirth" label="Date Of Birth" value={`${formatDate(application.dateOfBirth)} (Age ${intToText(application.age)})`} />
                      <Fact id="txtEmail" label="Email" value={application.email} />
                      <Fact id="txtPhone" label="Phone" value={application.mobile} />
                      <Fact id="txtAddress" label="Address" value={address} />
                      <Fact id="txtReceivedOn" label="Received Date" value={formatDate(application.applicationDate)} />
                      <Fact id="txtSponsorContact" label="Sponsor Contact" value={application.sponsorContact} />
                    </Grid>
                    <Show when={application.guardianName}>
                      <TertiaryCard id="cardGuardian" title="Parent Or Guardian" description="Under 18: Safe Environment applies." actions={<Badge tone="warning">Minor</Badge>}>
                        <Grid cols={3}>
                          <Fact id="txtGuardianName" label="Name" value={application.guardianName} />
                          <Fact id="txtGuardianEmail" label="Email" value={application.guardianEmail} />
                          <Fact id="txtGuardianPhone" label="Phone" value={application.guardianPhone} />
                        </Grid>
                      </TertiaryCard>
                    </Show>
                    <TertiaryCard id="cardParishDetails" title="Parish Details">
                      <Grid cols={3}>
                        <Fact id="txtParishName" label="Parish Name" value={application.homeParish} />
                        <Fact id="txtParishCity" label="Parish City" value={application.parishCity} />
                        <Fact id="txtParishPastor" label="Pastor" value={application.parishPastor} />
                        <Fact id="txtParishPhone" label="Parish Phone" value={application.parishPhone} />
                      </Grid>
                    </TertiaryCard>
                    <TertiaryCard id="cardFamilyDetails" title="Family Details">
                      <Grid cols={2}>
                        <Stack gap={2}>
                          <Text weight="semibold">Father</Text>
                          <Fact id="txtFatherName" label="Name" value={application.fatherName} />
                          <Fact id="txtFatherOccupation" label="Occupation" value={application.fatherOccupation} />
                          <Fact id="txtFatherPhone" label="Phone" value={application.fatherPhone} />
                          <Fact id="txtFatherEmail" label="Email" value={application.fatherEmail} />
                        </Stack>
                        <Stack gap={2}>
                          <Text weight="semibold">Mother</Text>
                          <Fact id="txtMotherName" label="Name" value={application.motherName} />
                          <Fact id="txtMotherOccupation" label="Occupation" value={application.motherOccupation} />
                          <Fact id="txtMotherPhone" label="Phone" value={application.motherPhone} />
                          <Fact id="txtMotherEmail" label="Email" value={application.motherEmail} />
                        </Stack>
                      </Grid>
                    </TertiaryCard>
                    <TertiaryCard id="cardCitizenship" title="Citizenship And Ethnicity">
                      <Grid cols={3}>
                        <Fact id="txtUsCitizen" label="United States Citizen" value={yesNoLabel(application.isUsCitizen)} />
                        <Show when={application.isUsCitizen === false}>
                          <Fact id="txtOriginCountry" label="Country Of Origin" value={application.originCountryName} />
                        </Show>
                        <Fact id="txtEthnicity" label="Ethnicity" value={application.ethnicity} />
                      </Grid>
                    </TertiaryCard>
                    <TertiaryCard id="cardEducation" title="Education History">
                      <Stack gap={1}>
                        {application.education.map((row, index) => <Text key={`${row.school}${String(index)}`}>{[row.school, row.program, row.years].filter(Boolean).join(' · ')}</Text>)}
                      </Stack>
                    </TertiaryCard>
                    <Show when={application.priorFormation}>
                      <TertiaryCard id="cardPriorFormation" title="Prior Formation" actions={asksOtherStage(application) ? <Badge tone="info">Asks To Start In {stageLabel(application.intendedStageId)}</Badge> : undefined}>
                        <Stack gap={1}>
                          <Text>{application.priorFormation}</Text>
                          <Show when={asksOtherStage(application)}><Text size="xs" tone="muted">Reason: {application.startStageReason}</Text></Show>
                        </Stack>
                      </TertiaryCard>
                    </Show>
                  </Stack>
                </SecondaryCard>
                <ChecklistCard detail={detail} />
              </Stack>
              <SecondaryCard id="cardActivity" title="Activity" actions={<Icon as={History} />}>
                <Stack gap={3}>
                  {detail.activity.map((entry) => (
                    <Stack key={`${entry.at}${entry.text ?? ''}`} gap={0}>
                      <Text>{entry.text}</Text>
                      <Text size="xs" tone="muted">{entry.by} · {formatDateTimeMedium(entry.at)}</Text>
                    </Stack>
                  ))}
                </Stack>
              </SecondaryCard>
            </Grid>
          </PagePanel>
          <AcceptModal application={application} open={accepting} onClose={() => { setAccepting(false) }} />
          <ReturnModal application={application} open={returning} onClose={() => { setReturning(false) }} />
        </>
      ) : null}
    </Stack>
  )
  //#endregion
}
