import { Fact, Grid, Show, Stack, Text } from '@app/components/layout'
import { Alert, PrimaryCard, ProgressBar, SecondaryCard, Stepper } from '@app/components/ui'
import { formatDate, formatDateTimeMedium } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import type { PlacementDetail } from '../../types/Internships.types'
import { PLACEMENT_STEPS, stepOf } from '../../utils/internshipsUtils'

/** Overview: the placement, where it stands (stepper), the sponsor's site approval (display only) and the activity. */
export function OverviewTab({ placement }: { placement: PlacementDetail }) {
  //#region Render
  return (
    <Stack gap={4}>
      <PrimaryCard id="cardPlacementProgress" title="Progress">
        <Stack gap={4}>
          <Stepper steps={[...PLACEMENT_STEPS]} current={stepOf(placement.status)} />
          <ProgressBar value={placement.hoursLogged} max={placement.totalTarget} label={`Hours Logged: ${intToText(placement.hoursLogged)} Of ${intToText(placement.totalTarget)}`} tone={placement.hoursLogged >= placement.totalTarget ? 'success' : 'primary'} showValue />
        </Stack>
      </PrimaryCard>
      <PrimaryCard id="cardPlacementDetails" title="Placement">
        <Grid cols={3}>
          <Fact id="txtSeminarian" label="Seminarian" value={placement.seminarian} />
          <Fact id="txtSponsor" label="Sponsor" value={placement.sponsorName} />
          <Fact id="txtSite" label="Site" value={`${placement.siteName} (${placement.siteType})`} />
          <Fact id="txtSupervisor" label="Supervisor" value={placement.supervisorName} />
          <Fact id="txtSupervisorContact" label="Supervisor Contact" value={[placement.supervisorEmail, placement.supervisorPhone].filter(Boolean).join(' · ')} />
          <Fact id="txtChannel" label="Supervisor Channel" value={placement.channel} />
          <Fact id="txtTerm" label="Term" value={placement.term} />
          <Fact id="txtDates" label="Dates" value={`${formatDate(placement.start)} - ${formatDate(placement.end)}`} />
          <Fact id="txtTargets" label="Hour Targets" value={`${intToText(placement.weeklyTarget)} a week · ${intToText(placement.totalTarget)} in all`} />
          <Fact id="txtGoals" label="Goals" value={placement.goals} multiline />
        </Grid>
      </PrimaryCard>
      <SecondaryCard id="cardSponsorApproval" title="Sponsor Approval Of The Site" description="Given by the sponsor in its own portal; shown here only.">
        <Show when={placement.sponsorApproval} fallback={<Alert tone="warning" title="Waiting For The Sponsor">The site was sent to the sponsor for approval.</Alert>}>
          <Grid cols={2}>
            <Fact id="txtApprovedBy" label="Approved By" value={placement.sponsorApproval?.by} />
            <Fact id="txtApprovedOn" label="Approved On" value={formatDate(placement.sponsorApproval?.on)} />
          </Grid>
        </Show>
      </SecondaryCard>
      <SecondaryCard id="cardPlacementActivity" title="Activity">
        <Show when={placement.activity.length > 0} fallback={<Text tone="muted">No activity yet.</Text>}>
          <Stack gap={3}>
            {[...placement.activity].reverse().map((entry) => (
              <Stack key={`${entry.at}${entry.text}`} gap={0}>
                <Text>{entry.text}</Text>
                <Text size="xs" tone="muted">{entry.by} · {formatDateTimeMedium(entry.at)}</Text>
              </Stack>
            ))}
          </Stack>
        </Show>
      </SecondaryCard>
      <Show when={placement.status === 'Reviewed'}>
        <Alert tone="success" title="Reviewed">The final supervisor evaluation is reviewed.</Alert>
      </Show>
      <Show when={placement.status === 'Running'}>
        <Alert tone="info" title="Running">The seminarian logs his hours each week; the supervisor confirms them.</Alert>
      </Show>
    </Stack>
  )
  //#endregion
}
