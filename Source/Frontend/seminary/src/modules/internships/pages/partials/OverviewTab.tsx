import { Fact, Grid, Show, Stack, Text } from '@app/components/layout'
import { Alert, SecondaryCard, TertiaryCard, Stepper } from '@app/components/ui'
import { formatDate, formatDateTimeMedium } from '@app/utilities/dateFormat'
import type { Placement, PlacementHistory } from '../../types/Internships.types'
import { PLACEMENT_STATUS, PLACEMENT_STEPS, hoursText, methodLabel, termLabel } from '../../utils/internshipsUtils'

/** Overview: the placement, where it stands (stepper), the sponsor's site approval and the activity. */
export function OverviewTab({ placement, history }: { placement: Placement; history: PlacementHistory[] }) {
  //#region Render
  return (
    <Stack gap={4}>
      <SecondaryCard id="cardPlacementProgress" title="Progress">
        <Stack gap={4}>
          <Stepper steps={PLACEMENT_STEPS} current={placement.status - 1} />
          <Grid cols={2}>
            <Fact id="txtHoursLogged" label="Hours Logged" value={hoursText(placement.hoursLogged)} />
            <Fact id="txtHoursConfirmed" label="Hours Confirmed" value={hoursText(placement.hoursConfirmed)} />
          </Grid>
        </Stack>
      </SecondaryCard>
      <SecondaryCard id="cardPlacementDetails" title="Placement">
        <Grid cols={3}>
          <Fact id="txtSeminarian" label="Seminarian" value={placement.seminarianName} />
          <Fact id="txtSponsor" label="Sponsor" value={placement.sponsorName ?? ''} />
          <Fact id="txtSite" label="Site" value={`${placement.siteName} (${placement.typeName})`} />
          <Fact id="txtSupervisor" label="Supervisor" value={placement.supervisorName ?? ''} />
          <Fact id="txtSupervisorContact" label="Supervisor Contact" value={[placement.supervisorEmail, placement.supervisorPhone].filter(Boolean).join(' · ')} />
          <Fact id="txtEvaluationMethod" label="Evaluation Method" value={methodLabel(placement.evaluationMethod)} />
          <Fact id="txtTerm" label="Term" value={termLabel(placement.term)} />
          <Fact id="txtDates" label="Dates" value={`${formatDate(placement.startDate)} - ${formatDate(placement.endDate)}`} />
          <Fact id="txtHoursPerWeek" label="Hours Per Week" value={hoursText(placement.hoursPerWeek)} />
          <Fact id="txtGoals" label="Goals" value={placement.goals ?? ''} multiline />
        </Grid>
      </SecondaryCard>
      <TertiaryCard id="cardSponsorApproval" title="Sponsor Approval Of The Site" description="Given by the sponsor; the Admin records who approved it and when.">
        <Show when={placement.sponsorApprovedOn} fallback={<Alert tone="warning" title="Waiting For The Sponsor">The sponsor has not approved the site yet.</Alert>}>
          <Grid cols={2}>
            <Fact id="txtApprovedBy" label="Approved By" value={placement.sponsorApprovedBy ?? ''} />
            <Fact id="txtApprovedOn" label="Approved On" value={formatDate(placement.sponsorApprovedOn)} />
          </Grid>
        </Show>
      </TertiaryCard>
      <TertiaryCard id="cardPlacementActivity" title="Activity">
        <Show when={history.length > 0} fallback={<Text tone="muted">No activity yet.</Text>}>
          <Stack gap={3}>
            {history.map((entry) => (
              <Stack key={`${entry.at}${entry.text ?? ''}`} gap={0}>
                <Text>{entry.text ?? ''}</Text>
                <Text size="xs" tone="muted">{[entry.by, formatDateTimeMedium(entry.at)].filter(Boolean).join(' · ')}</Text>
              </Stack>
            ))}
          </Stack>
        </Show>
      </TertiaryCard>
      <Show when={placement.status === PLACEMENT_STATUS.reviewed}>
        <Alert tone="success" title="Reviewed">The final supervisor evaluation is reviewed.</Alert>
      </Show>
      <Show when={placement.status === PLACEMENT_STATUS.running}>
        <Alert tone="info" title="Running">The seminarian logs his hours each week; the supervisor confirms them.</Alert>
      </Show>
    </Stack>
  )
  //#endregion
}
