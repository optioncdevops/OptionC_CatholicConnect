import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, PrimaryCard, SecondaryCard, TertiaryCard } from '@app/components/ui'
import type { SnapshotItemView, SnapshotView } from '../../utils/applicantUtils'

export interface ProfileSnapshotViewProps {
  view: SnapshotView
}

/** One list of the snapshot (experience, education, certifications) as tertiary cards; nothing when the list is empty. */
function SnapshotList({ id, title, items }: { id: string; title: string; items: SnapshotItemView[] }) {
  //#region Render
  return (
    <Show when={items.length > 0}>
      <SecondaryCard id={id} title={title}>
        <Stack gap={3}>
          {items.map((item) => (
            <TertiaryCard key={item.key} id={`${id}${item.key}`} title={item.title} description={item.subtitle}>
              <Show when={item.description}>
                <Fact id={`txt${id}${item.key}Description`} label="Description" value={item.description} multiline />
              </Show>
            </TertiaryCard>
          ))}
        </Stack>
      </SecondaryCard>
    </Show>
  )
  //#endregion
}

/**
 * The applicant's profile as it was sent with the application (PHASE.md JP5 D5-4, JP-D13: never the live profile): names, e-mail, places, headline, about,
 * experience, education, certifications, skills, languages and the badges the seeker chose to show. Every text is shown as plain text.
 */
export function ProfileSnapshotView({ view }: ProfileSnapshotViewProps) {
  //#region Render
  return (
    <PrimaryCard id="cardApplicantProfile" title="Profile" description="As sent with the application.">
      <Stack gap={4}>
        <Grid cols={3}>
          {view.facts.map((fact) => <Fact key={fact.key} id={`txtApplicantProfile${fact.key}`} label={fact.label} value={fact.value} />)}
        </Grid>
        <Show when={view.about}>
          <Fact id="txtApplicantProfileAbout" label="About" value={view.about} multiline />
        </Show>
        <SnapshotList id="cardApplicantExperience" title="Experience" items={view.experiences} />
        <SnapshotList id="cardApplicantEducation" title="Education" items={view.education} />
        <SnapshotList id="cardApplicantCertifications" title="Certifications" items={view.certifications} />
        <Grid cols={2}>
          <Fact id="txtApplicantProfileSkills" label="Skills" value={view.skills} />
          <Fact id="txtApplicantProfileLanguages" label="Languages" value={view.languages} />
        </Grid>
        <Show when={view.badges.length > 0}>
          <Stack gap={2}>
            <Text tone="muted" size="xs" weight="medium">Badges</Text>
            <Row gap={2} wrap>
              {view.badges.map((badge) => <Badge key={badge} tone="gold">{badge}</Badge>)}
            </Row>
          </Stack>
        </Show>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
