import { useMemo } from 'react'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Avatar, Badge, SecondaryCard, ProgressBar } from '@app/components/ui'
import type { SeekerProfile } from '../../types/Profile.types'
import { accountName, completenessTone, missingItemLabels } from '../../utils/profileUtils'

export interface ProfileCompletenessCardProps {
  profile: SeekerProfile
}

/** The top of My Profile: who the account is (read only, from Catholic Connect), the completeness bar and the items still missing. */
export function ProfileCompletenessCard({ profile }: ProfileCompletenessCardProps) {
  //#region Functions
  const missing = useMemo(() => missingItemLabels(profile.completeness.missing), [profile.completeness.missing])
  const { account } = profile
  //#endregion

  //#region Render
  return (
    <SecondaryCard id="cardProfileCompleteness" title="Profile Completeness">
      <Grid cols={2} gap={6}>
        <Row gap={4}>
          <Avatar name={accountName(profile)} size="lg" />
          <Grid cols={2} gap={4}>
            <Fact id="txtProfileName" label="Name" value={accountName(profile)} />
            <Fact id="txtProfileEmail" label="E-mail" value={account.email} />
            <Fact id="txtProfileParish" label="Parish" value={account.parishName} />
            <Show when={account.vicariateName}>
              <Fact id="txtProfileDeanery" label="Deanery" value={account.vicariateName} />
            </Show>
            <Show when={account.dioceseName}>
              <Fact id="txtProfileDiocese" label="Diocese" value={account.dioceseName} />
            </Show>
            <Show when={account.organizationName}>
              <Fact id="txtProfileOrganization" label="Organization" value={account.organizationName} />
            </Show>
          </Grid>
        </Row>
        <Stack gap={4}>
          <ProgressBar value={profile.completeness.percent} label="Complete" tone={completenessTone(profile.completeness.percent)} showValue />
          <Show when={missing.length > 0} fallback={<Text id="txtProfileComplete" tone="success">Your profile is complete.</Text>}>
            <Stack gap={2}>
              <Text id="txtProfileMissing" tone="muted">Still missing:</Text>
              <Row gap={2} wrap>
                {missing.map((label) => <Badge key={label} tone="warning">{label}</Badge>)}
              </Row>
            </Stack>
          </Show>
        </Stack>
      </Grid>
    </SecondaryCard>
  )
  //#endregion
}
