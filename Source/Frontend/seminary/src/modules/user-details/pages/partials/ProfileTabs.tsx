import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, SecondaryCard, TertiaryCard } from '@app/components/ui'
import { formatDate, formatDateTimeMedium } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import type { SeminarianDetail, StageHistoryRow } from '../../types/Seminarians.types'
import { fullName, sponsorTypeLabel, sponsorTypeTone } from '../../utils/seminariansUtils'

interface TabProps {
  detail: SeminarianDetail
}

//#region Columns
const STAGE_COLUMNS: ColumnDef<StageHistoryRow>[] = [
  { id: 'stage', header: 'Stage', accessorKey: 'stageName', cell: ({ row }) => <Badge tone="primary">{row.original.stageName}</Badge> },
  { id: 'yearLevel', header: 'Year Level', accessorFn: (entry) => entry.yearLevel ?? '' },
  { id: 'start', header: 'Start', accessorFn: (entry) => entry.startDate ?? '', cell: ({ row }) => formatDate(row.original.startDate) },
  { id: 'end', header: 'End', accessorFn: (entry) => entry.endDate ?? '', cell: ({ row }) => (row.original.endDate ? formatDate(row.original.endDate) : <Badge tone="success" dot>Current</Badge>) },
  { id: 'days', header: 'Days In Stage', accessorKey: 'days', meta: { align: 'right' }, cell: ({ row }) => intToText(row.original.days) },
  { id: 'paused', header: 'Paused For Leave', accessorKey: 'pausedDays', meta: { align: 'right' }, cell: ({ row }) => (row.original.pausedDays > 0 ? `${intToText(row.original.pausedDays)} Days` : '-') },
]
//#endregion

/** Personal: read only; the details belong to the sponsor. The phone, the address and the guardian are shown with full access only. */
export function PersonalTab({ detail: { profile } }: TabProps) {
  //#region Render
  const full = profile.access === 1
  const address = [profile.addressLine, profile.city, profile.stateName].filter((part) => part && part.trim() !== '').join(', ')
  return (
    <SecondaryCard id="cardPersonal" title="Personal">
      <Stack gap={4}>
        <Alert tone="info" title="Read Only">Personal details belong to the sponsor and are edited in the sponsor&apos;s portal.</Alert>
        <Grid cols={3}>
          <Fact id="txtName" label="Name" value={fullName(profile)} />
          <Show when={profile.religiousName}>
            <Fact id="txtReligiousName" label="Religious Name" value={profile.religiousName} />
          </Show>
          <Fact id="txtDateOfBirth" label="Date Of Birth" value={`${formatDate(profile.dateOfBirth)} (Age ${intToText(profile.age)})`} />
          <Fact id="txtEmail" label="Email" value={profile.email} />
          <Fact id="txtParish" label="Home Parish" value={profile.homeParish} />
          <Show when={full}>
            <Fact id="txtPhone" label="Phone" value={profile.mobile} />
            <Fact id="txtAddress" label="Address" value={address} />
          </Show>
        </Grid>
        <Show when={full && profile.guardianName}>
          <TertiaryCard id="cardGuardian" title="Parent Or Guardian" description="A minor: Safe Environment applies." actions={<Badge tone="warning">Minor</Badge>}>
            <Grid cols={3}>
              <Fact id="txtGuardianName" label="Name" value={profile.guardianName} />
              <Fact id="txtGuardianEmail" label="Email" value={profile.guardianEmail} />
              <Fact id="txtGuardianPhone" label="Phone" value={profile.guardianPhone} />
            </Grid>
          </TertiaryCard>
        </Show>
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}

/** Sponsor: the diocese or congregation and its contact. */
export function SponsorTab({ detail: { profile } }: TabProps) {
  //#region Render
  return (
    <SecondaryCard id="cardSponsor" title="Sponsor" actions={<Badge tone={sponsorTypeTone(profile.sponsorType)}>{sponsorTypeLabel(profile.sponsorType)}</Badge>}>
      <Grid cols={3}>
        <Fact id="txtSponsorName" label="Sponsor" value={profile.sponsorName} />
        <Fact id="txtSponsorType" label="Sponsor Type" value={sponsorTypeLabel(profile.sponsorType)} />
        <Fact id="txtSponsorContact" label="Sponsor Contact" value={profile.sponsorContact} />
        <Show when={profile.isProfessedReligious}>
          <Fact id="txtProfessedReligious" label="Professed Religious" value="Yes" />
        </Show>
      </Grid>
    </SecondaryCard>
  )
  //#endregion
}

/** Formation: the current stage, the time in stage (leave excluded), the Formator, the spiritual director (full access only) and the stage history. */
export function FormationTab({ detail: { profile, stageHistory } }: TabProps) {
  //#region Render
  const onLeave = profile.status === 2
  const days = profile.daysInStage === null ? '' : `${intToText(profile.daysInStage)} Days`
  return (
    <Stack gap={4}>
      <SecondaryCard id="cardFormationNow" title="Current Formation">
        <Grid cols={4}>
          <Fact id="txtStage" label="Stage" value={profile.stageName} />
          <Fact id="txtYearLevel" label="Year Level" value={profile.yearLevel} />
          <Fact id="txtTimeInStage" label="Time In Stage" value={onLeave && days ? `${days} (Paused For Leave)` : days} />
          <Fact id="txtFormator" label="Formator" value={profile.formatorName} />
          <Show when={profile.access === 1}>
            <Fact id="txtSpiritualDirector" label="Spiritual Director" value={profile.spiritualDirector} />
            <Fact id="txtSpiritualDirectorFrom" label="Spiritual Director Since" value={formatDate(profile.spiritualDirectorFrom)} />
          </Show>
        </Grid>
      </SecondaryCard>
      <SecondaryCard id="cardStageHistory" title="Stage History" description="Days of leave do not count as time in stage." flush>
        <DataTable id="tblStageHistory" columns={STAGE_COLUMNS} data={stageHistory} getRowId={(entry) => String(entry.id)} searchable={false} columnMenu={false} hidePrint embedded emptyTitle="No Stage History" />
      </SecondaryCard>
    </Stack>
  )
  //#endregion
}

/** History: every change of this seminarian, newest first. */
export function HistoryTab({ detail: { history } }: TabProps) {
  //#region Render
  return (
    <SecondaryCard id="cardHistory" title="History">
      <Stack gap={3}>
        <Show when={history.length === 0}><Text tone="muted">No History Yet</Text></Show>
        {history.map((entry) => (
          <Stack key={`${entry.at}${entry.text ?? ''}`} gap={0}>
            <Text>{entry.text}</Text>
            <Text size="xs" tone="muted">{entry.by} · {formatDateTimeMedium(entry.at)}</Text>
          </Stack>
        ))}
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}
