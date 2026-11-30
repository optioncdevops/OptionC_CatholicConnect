import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { Eye, Printer } from '@app/components/icons/fontAwesome'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { formatDate, formatDateTimeMedium } from '@app/utilities/dateFormat'
import { intToText, toPascalCase } from '@app/utilities/valueConvert'
import type { CompletedCourse, ProfileEvaluation, ProfilePlacement, SeminarianProfile, StageHistoryRow } from '../../types/Seminarians.types'
import { SEMINARIANS_PATHS, groupCourses, toneOfStatus } from '../../utils/seminariansUtils'

interface TabProps {
  profile: SeminarianProfile
}

//#region Columns
const STAGE_COLUMNS: ColumnDef<StageHistoryRow>[] = [
  { id: 'stage', header: 'Stage', accessorKey: 'stage', cell: ({ row }) => <Badge tone="primary">{row.original.stage}</Badge> },
  { id: 'yearLevel', header: 'Year Level', accessorKey: 'yearLevel' },
  { id: 'start', header: 'Start', accessorKey: 'start', cell: ({ row }) => formatDate(row.original.start) },
  { id: 'end', header: 'End', accessorFn: (entry) => entry.end ?? '', cell: ({ row }) => (row.original.end ? formatDate(row.original.end) : <Badge tone="success" dot>Current</Badge>) },
  { id: 'days', header: 'Days In Stage', accessorKey: 'days', meta: { align: 'right' }, cell: ({ row }) => intToText(row.original.days) },
  { id: 'paused', header: 'Paused For Leave', accessorKey: 'pausedDays', meta: { align: 'right' }, cell: ({ row }) => (row.original.pausedDays > 0 ? `${intToText(row.original.pausedDays)} Days` : '-') },
]

const COURSE_COLUMNS: ColumnDef<CompletedCourse>[] = [
  { id: 'code', header: 'Course', accessorKey: 'code' },
  { id: 'title', header: 'Title', accessorKey: 'title' },
  { id: 'area', header: 'Area', accessorKey: 'area' },
  { id: 'credits', header: 'Credits', accessorKey: 'credits', meta: { align: 'right' } },
  { id: 'grade', header: 'Grade', accessorKey: 'grade', cell: ({ row }) => <Badge tone="success">{row.original.grade}</Badge> },
  { id: 'faculty', header: 'Faculty', accessorKey: 'faculty' },
]

const PLACEMENT_COLUMNS: ColumnDef<ProfilePlacement>[] = [
  { id: 'site', header: 'Site', accessorKey: 'site', cell: ({ row }) => <Stack gap={0}><Text weight="semibold">{row.original.site}</Text><Text size="xs" tone="muted">{row.original.siteType}</Text></Stack> },
  { id: 'term', header: 'Term', accessorKey: 'term' },
  { id: 'hours', header: 'Hours Logged', accessorKey: 'hours', meta: { align: 'right' }, cell: ({ row }) => `${intToText(row.original.hours)} / ${intToText(row.original.target)}` },
  { id: 'status', header: 'Status', accessorKey: 'status', cell: ({ row }) => <Badge tone={toneOfStatus(row.original.status)} dot>{row.original.status}</Badge> },
]
//#endregion

/** Personal: read only; the details belong to the sponsor. */
export function PersonalTab({ profile }: TabProps) {
  //#region Render
  const full = profile.scope === 'full'
  return (
    <PrimaryCard id="cardPersonal" title="Personal">
      <Stack gap={4}>
        <Alert tone="info" title="Read Only">Personal details belong to the sponsor and are edited in the sponsor&apos;s portal.</Alert>
        <Grid cols={3}>
          <Fact id="txtName" label="Name" value={profile.name} />
          <Fact id="txtDateOfBirth" label="Date Of Birth" value={`${formatDate(profile.dateOfBirth)} (Age ${intToText(profile.age)})`} />
          <Fact id="txtEmail" label="Email" value={profile.email} />
          <Fact id="txtParish" label="Home Parish" value={profile.parish} />
          <Show when={full}>
            <Fact id="txtPhone" label="Phone" value={profile.phone} />
            <Fact id="txtAddress" label="Address" value={profile.address} />
            <Fact id="txtBaptism" label="Baptism" value={formatDate(profile.baptismDate)} />
            <Fact id="txtConfirmation" label="Confirmation" value={formatDate(profile.confirmationDate)} />
          </Show>
        </Grid>
        <Show when={profile.guardian}>
          <SecondaryCard id="cardGuardian" title="Parent Or Guardian" description="A minor: Safe Environment applies." actions={<Badge tone="warning">Minor</Badge>}>
            <Grid cols={3}>
              <Fact id="txtGuardianName" label="Name" value={profile.guardian?.name} />
              <Fact id="txtGuardianEmail" label="Email" value={profile.guardian?.email} />
              <Fact id="txtGuardianPhone" label="Phone" value={profile.guardian?.phone} />
            </Grid>
          </SecondaryCard>
        </Show>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}

/** Sponsor: the diocese or congregation, who decides (Bishop or Provincial) and the Vocation Director. */
export function SponsorTab({ profile }: TabProps) {
  //#region Render
  return (
    <PrimaryCard id="cardSponsor" title="Sponsor" actions={<Badge tone={profile.sponsor.type === 'Religious' ? 'gold' : 'primary'}>{profile.sponsor.type}</Badge>}>
      <Grid cols={3}>
        <Fact id="txtSponsorName" label="Sponsor" value={profile.sponsor.name} />
        <Fact id="txtSponsorType" label="Sponsor Type" value={profile.sponsor.type} />
        <Fact id="txtApprovalAuthority" label="Sponsor Approval Authority" value={profile.sponsor.approvalAuthority} />
        <Fact id="txtVocationDirector" label="Vocation Director" value={profile.sponsor.vocationDirector} />
        <Fact id="txtSponsorContact" label="Contact" value={profile.sponsor.contactEmail} />
      </Grid>
    </PrimaryCard>
  )
  //#endregion
}

/** Formation: the stage history (days in stage, paused for leave), the Formator and the spiritual director (name and dates only). */
export function FormationTab({ profile }: TabProps) {
  //#region Render
  return (
    <Stack gap={4}>
      <PrimaryCard id="cardFormationNow" title="Current Formation">
        <Grid cols={4}>
          <Fact id="txtStage" label="Stage" value={profile.stage} />
          <Fact id="txtYearLevel" label="Year Level" value={profile.yearLevel} />
          <Fact id="txtTimeInStage" label="Time In Stage" value={profile.leave ? `${profile.timeInStage} (Paused For Leave)` : profile.timeInStage} />
          <Fact id="txtFormator" label="Formator" value={profile.formator} />
          <Show when={profile.scope === 'full'}>
            <Fact id="txtSpiritualDirector" label="Spiritual Director" value={profile.spiritualDirector} />
            <Fact id="txtSpiritualDirectorDates" label="Spiritual Director Dates" value={profile.spiritualDirectorStart ? `${formatDate(profile.spiritualDirectorStart)} – ${profile.spiritualDirectorEnd ? formatDate(profile.spiritualDirectorEnd) : 'Now'}` : ''} />
          </Show>
        </Grid>
      </PrimaryCard>
      <PrimaryCard id="cardStageHistory" title="Stage History" description="Days of leave do not count as time in stage." flush>
        <DataTable id="tblStageHistory" columns={STAGE_COLUMNS} data={profile.stageHistory} getRowId={(entry) => `${entry.stage}${entry.start}`} searchable={false} columnMenu={false} hidePrint embedded emptyTitle="No Stage History" />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}

/** Evaluations: every evaluation of him (cycle, version, status, released on); Open goes to the evaluation. */
export function EvaluationsTab({ profile }: TabProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Columns
  const columns: ColumnDef<ProfileEvaluation>[] = [
    { id: 'cycle', header: 'Cycle', accessorKey: 'cycle' },
    { id: 'version', header: 'Version', accessorKey: 'version', cell: ({ row }) => `V${intToText(row.original.version)}` },
    { id: 'status', header: 'Status', accessorKey: 'status', cell: ({ row }) => <Badge tone={toneOfStatus(row.original.status)} dot>{row.original.status}</Badge> },
    { id: 'releasedOn', header: 'Released On', accessorFn: (item) => item.releasedOn ?? '', cell: ({ row }) => formatDate(row.original.releasedOn) || '-' },
    actionsColumn<ProfileEvaluation>((item) => [
      { key: 'open', id: 'menuItemOpenEvaluation', label: 'Open', icon: <Icon as={Eye} />, onSelect: () => { void navigate(SEMINARIANS_PATHS.evaluation, { state: { id: item.id } }) } },
    ], (item) => item.cycle),
  ]
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="cardEvaluations" title="Evaluations" flush>
      <DataTable id="tblProfileEvaluations" columns={columns} data={profile.evaluations} getRowId={(item) => String(item.id)} searchable={false} columnMenu={false} hidePrint embedded emptyTitle="No Evaluations Yet" />
    </PrimaryCard>
  )
  //#endregion
}

/** Academics: his completed courses (locked semesters, passing grade) by year and term, credits and the theology prerequisites. No GPA. */
export function AcademicsTab({ profile }: TabProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  const prerequisite = (label: string, have: number, need: number, done: boolean) => <Badge tone={done ? 'success' : 'danger'} dot>{label} {intToText(have)}/{intToText(need)}</Badge>
  return (
    <Stack gap={4}>
      <PrimaryCard
        id="cardCredits"
        title="Completed Courses"
        description="Courses with a passing grade in a locked semester. Courses and grades are kept on Academics."
        actions={<Button id="btnPrintTranscript" size="sm" variant="outline" startIcon={<Icon as={Printer} />} onClick={() => { void navigate(SEMINARIANS_PATHS.transcript, { state: { seminarianId: profile.id } }) }}>Print Transcript</Button>}
      >
        <Grid cols={3}>
          <Fact id="txtTotalCredits" label="Credits Earned" value={intToText(profile.credits.total)} />
          <Fact id="txtPhilosophyCredits" label="Theology Prerequisite · Philosophy" value={prerequisite('Philosophy', profile.prerequisites.philosophy.have, profile.prerequisites.philosophy.need, profile.prerequisites.philosophy.ok)} />
          <Fact id="txtTheologyCredits" label="Theology Prerequisite · Undergraduate Theology" value={prerequisite('Theology', profile.prerequisites.theology.have, profile.prerequisites.theology.need, profile.prerequisites.theology.ok)} />
        </Grid>
      </PrimaryCard>
      <Show when={profile.courses.length === 0}>
        <Alert tone="info" title="No Completed Courses Yet">Grades appear here when a semester is locked.</Alert>
      </Show>
      {groupCourses(profile.courses).map((group) => (
        <PrimaryCard key={group.key} id={`cardCourses${toPascalCase(group.key)}`} title={group.label} actions={<Badge tone="primary">{intToText(group.credits)} Credits</Badge>} flush>
          <DataTable id={`tblCourses${toPascalCase(group.key)}`} columns={COURSE_COLUMNS} data={group.courses} getRowId={(course) => String(course.offeringId)} searchable={false} columnMenu={false} hidePrint embedded />
        </PrimaryCard>
      ))}
    </Stack>
  )
  //#endregion
}

/** Internships: his placements with hours logged. */
export function InternshipsTab({ profile }: TabProps) {
  //#region Render
  return (
    <PrimaryCard id="cardInternships" title="Internships" flush>
      <DataTable id="tblProfilePlacements" columns={PLACEMENT_COLUMNS} data={profile.placements} getRowId={(item) => String(item.id)} searchable={false} columnMenu={false} hidePrint embedded emptyTitle="No Placements Yet" />
    </PrimaryCard>
  )
  //#endregion
}

/** Milestones: Candidacy to Priesthood, each received (with its date), petitioned (its status) or not yet. */
export function MilestonesTab({ profile }: TabProps) {
  //#region Render
  return (
    <PrimaryCard id="cardMilestones" title="Milestones">
      <Grid cols={3}>
        {profile.milestones.map((item) => (
          <SecondaryCard key={item.name} id={`cardMilestone${item.name}`} title={item.name}>
            <Row gap={2} wrap>
              {item.notApplicable ? <Badge>Not Applicable · Professed Religious</Badge> : item.received ? <Badge tone="success" dot>Received {formatDate(item.received)}</Badge> : <Badge>Not Yet</Badge>}
              <Show when={item.petition}><Badge tone={toneOfStatus(item.petition ?? '')}>Petition: {item.petition}</Badge></Show>
            </Row>
          </SecondaryCard>
        ))}
      </Grid>
    </PrimaryCard>
  )
  //#endregion
}

/** History: every change of this seminarian, newest first. */
export function HistoryTab({ profile }: TabProps) {
  //#region Render
  return (
    <PrimaryCard id="cardHistory" title="History">
      <Stack gap={3}>
        {profile.history.map((entry) => (
          <Stack key={`${entry.at}${entry.text}`} gap={0}>
            <Text>{entry.text}</Text>
            <Text size="xs" tone="muted">{entry.by} · {formatDateTimeMedium(entry.at)}</Text>
          </Stack>
        ))}
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
